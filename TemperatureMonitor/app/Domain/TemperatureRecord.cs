namespace TemperatureMonitor.Domain;

/// <summary>SQLiteに保存された温度データを表します。</summary>
public readonly record struct TemperatureRecord(string SensorId, DateTimeOffset MeasuredAtUtc, double TempC);
