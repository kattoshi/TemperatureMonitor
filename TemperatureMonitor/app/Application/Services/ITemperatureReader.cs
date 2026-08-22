using TemperatureMonitor.Domain;

namespace TemperatureMonitor.Application.Services;

/// <summary>温度センサーから現在値を読み取る抽象です。</summary>
public interface ITemperatureReader
{
    /// <summary>読み取り対象のセンサーID一覧を取得します。</summary>
    IReadOnlyList<string> SensorIds { get; }

    /// <summary>指定したセンサーから温度を読み取ります。</summary>
    /// <param name="sensorId">読み取るセンサーIDです。</param>
    /// <returns>読み取り結果です。</returns>
    ReadResult Read(string sensorId);
}
