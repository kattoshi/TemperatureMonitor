using System.Globalization;
using System.Text.RegularExpressions;
using TemperatureMonitor.Application.Services;
using TemperatureMonitor.Domain;

namespace TemperatureMonitor.Infrastructure.Sensors;

/// <summary>Linuxの1-Wire sysfsからDS18B20の温度を読み取ります。</summary>
public sealed class OneWireTemperatureReader(string oneWireRoot, IReadOnlyList<string> sensorIds) : ITemperatureReader
{
    /// <summary>読み取り対象のセンサーID一覧を取得します。</summary>
    public IReadOnlyList<string> SensorIds { get; } = sensorIds;

    /// <summary>w1_slaveを読み取り、CRC確認後に摂氏温度へ変換します。</summary>
    /// <param name="sensorId">読み取るDS18B20のセンサーIDです。</param>
    /// <returns>読み取り結果です。</returns>
    public ReadResult Read(string sensorId)
    {
        var w1SlavePath = Path.Combine(oneWireRoot, sensorId, "w1_slave");

        if (!File.Exists(w1SlavePath))
        {
            return ReadResult.Fail($"File not found: {w1SlavePath}");
        }

        string[] lines;
        try
        {
            lines = File.ReadAllLines(w1SlavePath);
        }
        catch (Exception ex)
        {
            return ReadResult.Fail($"Read failed: {ex.Message}");
        }

        if (lines.Length < 2)
        {
            return ReadResult.Fail("Invalid sensor output (less than 2 lines)");
        }

        if (!lines[0].Contains("YES", StringComparison.OrdinalIgnoreCase))
        {
            return ReadResult.Fail("CRC check failed");
        }

        var match = Regex.Match(lines[1], @"t=(-?\d+)");
        if (!match.Success)
        {
            return ReadResult.Fail("Temperature token not found");
        }

        if (!int.TryParse(match.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var milliCelsius))
        {
            return ReadResult.Fail("Temperature token parse failed");
        }

        return ReadResult.Ok(milliCelsius / 1000.0);
    }
}
