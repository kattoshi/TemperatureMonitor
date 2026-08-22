using TemperatureMonitor.Application.Services;

namespace TemperatureMonitor.Presentation.Endpoints;

/// <summary>温度監視REST APIのエンドポイントを登録します。</summary>
public static class TemperatureEndpoints
{
    /// <summary>温度監視に必要なREST APIをアプリケーションへマッピングします。</summary>
    /// <param name="app">エンドポイントを登録するアプリケーションです。</param>
    /// <returns>エンドポイント登録後のアプリケーションです。</returns>
    public static IEndpointRouteBuilder MapTemperatureEndpoints(this IEndpointRouteBuilder app)
    {
        app.MapGet("/api/health", (TemperatureService service) => Results.Ok(new
        {
            status = "ok",
            timestampLocal = ApiDateTime.ToLocal(DateTimeOffset.UtcNow),
            databasePath = service.Options.DatabasePath,
            samplingIntervalMinutes = service.Options.SamplingIntervalMinutes,
            sensorIds = service.SensorIds
        }));

        app.MapGet("/api/temperatures/latest", async (string? sensorId, TemperatureService service) =>
        {
            var rows = await service.GetLatestAsync(sensorId);
            return Results.Ok(rows.Select(ApiDateTime.ToLocal));
        });

        app.MapGet("/api/temperatures/current", (string? sensorId, TemperatureService service) =>
            Results.Ok(service.GetCurrent(sensorId).Select(ApiDateTime.ToLocal)));

        app.MapGet("/api/temperatures", async (
            string? sensorId,
            DateTimeOffset? from,
            DateTimeOffset? to,
            int? limit,
            TemperatureService service) =>
        {
            var rows = await service.GetHistoryAsync(sensorId, from, to, limit);
            return Results.Ok(rows.Select(ApiDateTime.ToLocal));
        });

        return app;
    }
}

/// <summary>REST APIへ返す日時をOSのローカルタイムゾーンへ変換します。</summary>
static class ApiDateTime
{
    private static readonly TimeZoneInfo LocalTimeZone = TimeZoneInfo.Local;

    /// <summary>保存済み温度記録をローカル時刻のAPI応答へ変換します。</summary>
    public static object ToLocal(TemperatureMonitor.Domain.TemperatureRecord record) => new
    {
        sensorId = record.SensorId,
        measuredAtLocal = ToLocal(record.MeasuredAtUtc),
        tempC = record.TempC
    };

    /// <summary>現在温度をローカル時刻のAPI応答へ変換します。</summary>
    public static object ToLocal(TemperatureMonitor.Domain.CurrentTemperature reading) => new
    {
        sensorId = reading.SensorId,
        measuredAtLocal = ToLocal(reading.MeasuredAtUtc),
        tempC = reading.TempC,
        error = reading.Error
    };

    /// <summary>指定日時をOSのローカルタイムゾーンへ変換します。</summary>
    public static DateTimeOffset ToLocal(DateTimeOffset value)
        => TimeZoneInfo.ConvertTime(value, LocalTimeZone);
}
