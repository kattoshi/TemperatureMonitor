using System.Globalization;

namespace TemperatureMonitor.Settings;

/// <summary>温度監視アプリケーションの設定値を表します。</summary>
public sealed class TemperatureOptions
{
    public required string[] SensorIds { get; init; }

    public required string DatabasePath { get; init; }

    public required int SamplingIntervalMinutes { get; init; }

    public required string ListenUrl { get; init; }

    public required string OneWireRoot { get; init; }

    /// <summary>アプリケーション設定から温度監視設定を生成します。</summary>
    /// <param name="config">設定プロバイダーです。</param>
    /// <returns>読み込んだ温度監視設定です。</returns>
    public static TemperatureOptions FromConfiguration(IConfiguration config)
    {
        var configured = config.GetSection("SensorIds").Get<string[]>();
        var sensorIds = (configured is { Length: > 0 }
            ? configured
            : new[] { "28-000000012f4b", "28-00000001482f" })
            .Distinct(StringComparer.Ordinal)
            .ToArray();

        return new TemperatureOptions
        {
            SensorIds = sensorIds,
            DatabasePath = config["DatabasePath"] ?? Path.Combine(AppContext.BaseDirectory, "temperature.db"),
            SamplingIntervalMinutes = ParsePositiveInt(config["SamplingIntervalMinutes"], 10),
            ListenUrl = config["ListenUrl"] ?? "http://0.0.0.0:5000",
            OneWireRoot = config["OneWireRoot"] ?? "/sys/bus/w1/devices"
        };
    }

    /// <summary>正の整数設定を読み込み、無効な値には既定値を返します。</summary>
    private static int ParsePositiveInt(string? raw, int fallback)
    {
        if (int.TryParse(raw, NumberStyles.Integer, CultureInfo.InvariantCulture, out var value) && value > 0)
        {
            return value;
        }

        return fallback;
    }
}
