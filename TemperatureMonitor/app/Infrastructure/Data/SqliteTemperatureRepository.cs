using System.Globalization;
using Microsoft.Data.Sqlite;
using TemperatureMonitor.Application.Services;
using TemperatureMonitor.Domain;

namespace TemperatureMonitor.Infrastructure.Data;

/// <summary>SQLiteを使用して温度データを保存・検索します。</summary>
public sealed class SqliteTemperatureRepository(string dbPath) : ITemperatureRepository
{
    private readonly string _connectionString = $"Data Source={dbPath}";

    /// <summary>WALモードとNORMAL同期を設定した接続を開きます（突然の電源断時のDB破損対策）。</summary>
    private async Task<SqliteConnection> OpenConnectionAsync(CancellationToken ct = default)
    {
        var conn = new SqliteConnection(_connectionString);
        await conn.OpenAsync(ct);

        await using var pragmaCmd = conn.CreateCommand();
        pragmaCmd.CommandText = "PRAGMA journal_mode=WAL; PRAGMA synchronous=NORMAL;";
        await pragmaCmd.ExecuteNonQueryAsync(ct);

        return conn;
    }

    /// <summary>温度テーブルと検索用インデックスを作成します。</summary>
    public async Task InitializeAsync()
    {
        Directory.CreateDirectory(Path.GetDirectoryName(dbPath) ?? ".");

        await using var conn = await OpenConnectionAsync();

        var sql = @"
CREATE TABLE IF NOT EXISTS temperatures (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    sensor_id TEXT NOT NULL,
    measured_at_utc TEXT NOT NULL,
    temp_c REAL NOT NULL
);
CREATE INDEX IF NOT EXISTS idx_temperatures_sensor_time
ON temperatures(sensor_id, measured_at_utc DESC);";

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = sql;
        await cmd.ExecuteNonQueryAsync();
    }

    /// <summary>温度データをUTC時刻でSQLiteへ追加します。</summary>
    public async Task InsertAsync(string sensorId, DateTimeOffset measuredAtUtc, double tempC, CancellationToken ct)
    {
        await using var conn = await OpenConnectionAsync(ct);

        await using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
INSERT INTO temperatures(sensor_id, measured_at_utc, temp_c)
VALUES($sensorId, $measuredAtUtc, $tempC);";

        cmd.Parameters.AddWithValue("$sensorId", sensorId);
        cmd.Parameters.AddWithValue("$measuredAtUtc", measuredAtUtc.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
        cmd.Parameters.AddWithValue("$tempC", tempC);

        await cmd.ExecuteNonQueryAsync(ct);
    }

    /// <summary>センサーごとに保存済みの最新データを取得します。</summary>
    public async Task<IReadOnlyList<TemperatureRecord>> GetLatestAsync(IEnumerable<string> sensorIds)
    {
        var ids = sensorIds.Distinct(StringComparer.Ordinal).ToArray();
        var all = new List<TemperatureRecord>(ids.Length);

        await using var conn = await OpenConnectionAsync();

        foreach (var sensorId in ids)
        {
            await using var cmd = conn.CreateCommand();
            cmd.CommandText = @"
SELECT sensor_id, measured_at_utc, temp_c
FROM temperatures
WHERE sensor_id = $sensorId
ORDER BY measured_at_utc DESC
LIMIT 1;";
            cmd.Parameters.AddWithValue("$sensorId", sensorId);

            await using var reader = await cmd.ExecuteReaderAsync();
            if (await reader.ReadAsync())
            {
                all.Add(new TemperatureRecord(
                    reader.GetString(0),
                    DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
                    reader.GetDouble(2)));
            }
        }

        return all;
    }

    /// <summary>センサーID、期間、件数の条件で温度履歴を検索します。</summary>
    public async Task<IReadOnlyList<TemperatureRecord>> QueryAsync(
        IEnumerable<string> sensorIds,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int limit)
    {
        var ids = sensorIds.Distinct(StringComparer.Ordinal).ToArray();
        if (ids.Length == 0)
        {
            return Array.Empty<TemperatureRecord>();
        }

        await using var conn = await OpenConnectionAsync();

        await using var cmd = conn.CreateCommand();

        var idParams = new List<string>(ids.Length);
        for (var i = 0; i < ids.Length; i++)
        {
            var param = $"$id{i}";
            idParams.Add(param);
            cmd.Parameters.AddWithValue(param, ids[i]);
        }

        var where = $"sensor_id IN ({string.Join(",", idParams)})";
        if (from.HasValue)
        {
            where += " AND measured_at_utc >= $from";
            cmd.Parameters.AddWithValue("$from", from.Value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
        }

        if (to.HasValue)
        {
            where += " AND measured_at_utc <= $to";
            cmd.Parameters.AddWithValue("$to", to.Value.UtcDateTime.ToString("O", CultureInfo.InvariantCulture));
        }

        cmd.Parameters.AddWithValue("$limit", limit);
        cmd.CommandText = $@"
SELECT sensor_id, measured_at_utc, temp_c
FROM temperatures
WHERE {where}
ORDER BY measured_at_utc DESC
LIMIT $limit;";

        var rows = new List<TemperatureRecord>();
        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            rows.Add(new TemperatureRecord(
                reader.GetString(0),
                DateTimeOffset.Parse(reader.GetString(1), CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal),
                reader.GetDouble(2)));
        }

        return rows;
    }
}
