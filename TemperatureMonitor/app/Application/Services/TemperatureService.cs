using TemperatureMonitor.Domain;
using TemperatureMonitor.Settings;

namespace TemperatureMonitor.Application.Services;

/// <summary>センサー読み取りと温度データ操作を調整するアプリケーションサービスです。</summary>
public sealed class TemperatureService(
    ITemperatureRepository repository,
    ITemperatureReader reader,
    TemperatureOptions options)
{
    /// <summary>アプリケーション設定を取得します。</summary>
    public TemperatureOptions Options => options;

    /// <summary>読み取り対象のセンサーID一覧を取得します。</summary>
    public IReadOnlyList<string> SensorIds => reader.SensorIds;

    /// <summary>指定センサー、または全センサーの保存済み最新値を取得します。</summary>
    public async Task<IReadOnlyList<TemperatureRecord>> GetLatestAsync(string? sensorId)
    {
        var effectiveSensorIds = ResolveSensorIds(sensorId);
        return await repository.GetLatestAsync(effectiveSensorIds);
    }

    /// <summary>指定センサー、または全センサーから現在値を直接読み取ります。</summary>
    public IReadOnlyList<CurrentTemperature> GetCurrent(string? sensorId)
    {
        var effectiveSensorIds = ResolveSensorIds(sensorId);
        var measuredAtUtc = DateTimeOffset.UtcNow;

        return effectiveSensorIds
            .Select(id =>
            {
                var result = reader.Read(id);
                return new CurrentTemperature(
                    id,
                    measuredAtUtc,
                    result.IsSuccess ? result.TemperatureCelsius : null,
                    result.IsSuccess ? null : result.ErrorMessage);
            })
            .ToArray();
    }

    /// <summary>指定条件に一致する保存済み温度履歴を取得します。</summary>
    public async Task<IReadOnlyList<TemperatureRecord>> GetHistoryAsync(
        string? sensorId,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int? limit)
    {
        var effectiveSensorIds = ResolveSensorIds(sensorId);
        var maxRows = Math.Clamp(limit ?? 1000, 1, 10000);
        return await repository.QueryAsync(effectiveSensorIds, from, to, maxRows);
    }

    /// <summary>読み取り成功時の温度をリポジトリへ保存します。</summary>
    public async Task PersistReadingAsync(
        string sensorId,
        DateTimeOffset measuredAtUtc,
        ReadResult result,
        CancellationToken ct)
    {
        if (!result.IsSuccess)
        {
            return;
        }

        await repository.InsertAsync(sensorId, measuredAtUtc, result.TemperatureCelsius, ct);
    }

    /// <summary>対象センサーから現在値をまとめて読み取ります。</summary>
    public IEnumerable<(string SensorId, ReadResult Result)> CollectCurrentReadings()
    {
        foreach (var sensorId in reader.SensorIds)
        {
            yield return (sensorId, reader.Read(sensorId));
        }
    }

    /// <summary>クエリ指定を対象センサー一覧へ解決します。</summary>
    private IReadOnlyList<string> ResolveSensorIds(string? sensorId)
    {
        return string.IsNullOrWhiteSpace(sensorId)
            ? reader.SensorIds
            : new[] { sensorId };
    }
}
