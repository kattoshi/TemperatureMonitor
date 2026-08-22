namespace TemperatureMonitor.Domain;

/// <summary>センサーから直接取得した現在の温度を表します。</summary>
public sealed record CurrentTemperature(
    string SensorId,
    DateTimeOffset MeasuredAtUtc,
    double? TempC,
    string? Error);