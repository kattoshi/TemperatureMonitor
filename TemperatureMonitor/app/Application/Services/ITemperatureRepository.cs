using TemperatureMonitor.Domain;

namespace TemperatureMonitor.Application.Services;

/// <summary>温度データを永続化する抽象です。</summary>
public interface ITemperatureRepository
{
    /// <summary>保存先を初期化し、必要なテーブルとインデックスを作成します。</summary>
    Task InitializeAsync();

    /// <summary>1件の温度データを保存します。</summary>
    Task InsertAsync(string sensorId, DateTimeOffset measuredAtUtc, double tempC, CancellationToken ct);

    /// <summary>指定センサーごとの最新データを取得します。</summary>
    Task<IReadOnlyList<TemperatureRecord>> GetLatestAsync(IEnumerable<string> sensorIds);

    /// <summary>指定条件に一致する温度履歴を取得します。</summary>
    Task<IReadOnlyList<TemperatureRecord>> QueryAsync(
        IEnumerable<string> sensorIds,
        DateTimeOffset? from,
        DateTimeOffset? to,
        int limit);
}
