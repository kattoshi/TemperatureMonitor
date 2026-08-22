using TemperatureMonitor.Settings;

namespace TemperatureMonitor.Application.Services;

/// <summary>時計の10分単位に同期して温度を保存するバックグラウンドサービスです。</summary>
public sealed class TemperatureLoggingService(
    TemperatureService service,
    TemperatureOptions options,
    ILogger<TemperatureLoggingService> logger) : BackgroundService
{
    /// <summary>次回の保存時刻まで待機し、センサー値を読み取って保存します。</summary>
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        logger.LogInformation("温度ロギングを開始しました。間隔={IntervalMinutes}分", options.SamplingIntervalMinutes);

        while (!stoppingToken.IsCancellationRequested)
        {
            await DelayUntilNextScheduleAsync(options.SamplingIntervalMinutes, stoppingToken);
            var measuredAtUtc = DateTimeOffset.UtcNow;

            foreach (var (sensorId, result) in service.CollectCurrentReadings())
            {
                if (result.IsSuccess)
                {
                    await service.PersistReadingAsync(sensorId, measuredAtUtc, result, stoppingToken);
                    logger.LogInformation("センサーを保存しました。センサーID={SensorId} 温度={TempC:F3}℃", sensorId, result.TemperatureCelsius);
                }
                else
                {
                    logger.LogWarning("センサーの読み取りに失敗しました。センサーID={SensorId} 理由={Reason}", sensorId, result.ErrorMessage);
                }
            }

        }
    }

    /// <summary>現在時刻より後の10分単位の境界まで待機します。</summary>
    private static async Task DelayUntilNextScheduleAsync(int intervalMinutes, CancellationToken stoppingToken)
    {
        var now = DateTimeOffset.Now;
        var currentHour = new DateTimeOffset(
            now.Year,
            now.Month,
            now.Day,
            now.Hour,
            0,
            0,
            now.Offset);
        var nextMinute = ((now.Minute / intervalMinutes) + 1) * intervalMinutes;
        var next = currentHour.AddMinutes(nextMinute);

        await Task.Delay(next - now, stoppingToken);
    }
}
