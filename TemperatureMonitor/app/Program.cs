using TemperatureMonitor.Application.Services;
using TemperatureMonitor.Infrastructure.Data;
using TemperatureMonitor.Infrastructure.Sensors;
using TemperatureMonitor.Presentation.Endpoints;
using TemperatureMonitor.Settings;

var builder = WebApplication.CreateBuilder(args);
var options = TemperatureOptions.FromConfiguration(builder.Configuration);

// 設定されたURLでHTTPサーバーを待ち受けます。
builder.WebHost.UseUrls(options.ListenUrl);

// 各層の実装を登録し、サービス層からインターフェース経由で利用できるようにします。
builder.Services.AddSingleton(options);
builder.Services.AddSingleton<ITemperatureRepository>(_ => new SqliteTemperatureRepository(options.DatabasePath));
builder.Services.AddSingleton<ITemperatureReader>(_ => new OneWireTemperatureReader(options.OneWireRoot, options.SensorIds));
builder.Services.AddSingleton<TemperatureService>();
builder.Services.AddHostedService<TemperatureLoggingService>();

var app = builder.Build();

// APIを受け付ける前にSQLiteのテーブルとインデックスを初期化します。
await app.Services.GetRequiredService<ITemperatureRepository>().InitializeAsync();

// プレゼンテーション層のREST APIを登録してアプリケーションを起動します。
app.MapTemperatureEndpoints();
app.Run();
