# TemperatureMonitor

Raspberry Pi OS 上で DS18B20 温度センサーを監視する .NET 10 アプリケーションです。

## 概要

- Raspberry Pi の 1-Wire インターフェースから DS18B20 を読み取ります。
- 10分ごとに、毎時 `00`、`10`、`20`、`30`、`40`、`50` 分の時計境界で温度を SQLite に保存します。
- REST API から現在値、最新保存値、温度履歴を取得できます。
- データベースは UTC で保存し、REST API の日時は実行中 OS のローカルタイムゾーンへ変換して返します。
- センサーが1個未接続でも、他のセンサーの読み取りと API は継続します。

## 設計

本アプリケーションは、保守性とテスト容易性を考慮したレイヤードアーキテクチャーを採用しています。

```text
TemperatureMonitor/
├── app/
│   ├── Application/Services/       # アプリケーションサービスと抽象
│   ├── Domain/                     # ドメインモデル
│   ├── Infrastructure/Data/        # SQLite リポジトリ
│   ├── Infrastructure/Sensors/     # 1-Wire センサー読み取り
│   ├── Presentation/Endpoints/     # REST API
│   ├── Settings/                   # 設定値の読み込み
│   ├── Program.cs                  # DI登録とアプリ起動
│   └── TemperatureMonitor.csproj
└── publish/                        # 本番発行先
```

### レイヤーの責務

- **Presentation**: HTTP リクエストを受け取り、サービス層を呼び出して JSON を返します。
- **Application**: 温度の取得、保存、履歴検索、定期実行のユースケースを調整します。具体的な SQLite や sysfs の実装には依存しません。
- **Domain**: `TemperatureRecord`、`CurrentTemperature`、`ReadResult` など、アプリケーションで扱うデータ型を定義します。
- **Infrastructure**: `w1_slave` の読み取りと SQLite への保存を実装します。
- **Settings**: センサーID、保存間隔、DBパス、待ち受けURLなどの設定を扱います。

依存関係は次の方向です。

```text
Presentation -> Application -> Domain
Infrastructure -> Application / Domain
Settings -> Application
Program.cs -> 各レイヤーの具体実装をDI登録
```

### データフロー

```text
DS18B20
  -> Raspberry Pi 1-Wire sysfs (/sys/bus/w1/devices/<id>/w1_slave)
  -> OneWireTemperatureReader
  -> TemperatureLoggingService
  -> TemperatureService
  -> ITemperatureRepository
  -> SQLite (temperatures)
```

REST API の `current` は SQLite を経由せず、`OneWireTemperatureReader` からその時点の値を直接取得します。

## 必要環境

- Raspberry Pi OS
- DS18B20 と 4.7kΩ プルアップ抵抗
- GPIO4 の 1-Wire 接続（設定により変更可能）
- .NET 10 SDK または .NET 10 Runtime

1-Wire の確認:

```bash
ls /sys/bus/w1/devices/
cat /sys/bus/w1/devices/28-*/w1_slave
```

## ビルドと実行

```bash
cd TemperatureMonitor/app
export DOTNET_ROOT="$HOME/.dotnet"
export PATH="$HOME/.dotnet:$PATH"
dotnet build -c Release
dotnet run -c Release
```

本番用発行:

```bash
cd TemperatureMonitor/app
dotnet publish -c Release
```

発行先:

```text
TemperatureMonitor/publish/
```

発行済みアプリの起動:

```bash
cd TemperatureMonitor/publish
./TemperatureMonitor
```

既定の待ち受け先は `http://0.0.0.0:5000` です。変更例:

```bash
ListenUrl=http://0.0.0.0:5001 ./TemperatureMonitor
```

## 設定

環境変数で設定を上書きできます。

| 設定 | 既定値 | 説明 |
| --- | --- | --- |
| `SensorIds__0` | `28-000000012f4b` | 1個目のセンサーID |
| `SensorIds__1` | `28-00000001482f` | 2個目のセンサーID |
| `DatabasePath` | アプリケーションフォルダーの `temperature.db` | SQLiteファイル |
| `SamplingIntervalMinutes` | `10` | 時計境界の間隔（分） |
| `ListenUrl` | `http://0.0.0.0:5000` | HTTP待ち受けURL |
| `OneWireRoot` | `/sys/bus/w1/devices` | 1-Wire sysfs のルート |

ログ設定は [app/appsettings.json](TemperatureMonitor/app/appsettings.json) にあります。既定では `Warning` 以上を出力し、ASP.NET Core の通常のリクエストログを抑止します。アプリケーションの保存成功ログは `Information`、センサー読み取り失敗は `Warning` です。

## REST API

### ヘルスチェック

```http
GET /api/health
```

### 現在値

SQLite の保存値ではなく、リクエスト時点でセンサーを直接読み取ります。

```http
GET /api/temperatures/current
GET /api/temperatures/current?sensorId=28-00000001482f
```

### 保存済みの最新値

```http
GET /api/temperatures/latest
GET /api/temperatures/latest?sensorId=28-00000001482f
```

### 温度履歴

```http
GET /api/temperatures?limit=1000
GET /api/temperatures?sensorId=28-00000001482f&from=2026-08-22T00:00:00%2B09:00&to=2026-08-22T23:59:59%2B09:00
```

日時は DB 内では UTC、レスポンスでは OS のローカルタイムゾーンです。未接続センサーの `current` 結果は `tempC: null` と `error` を返します。

## SQLite スキーマ

```sql
CREATE TABLE temperatures (
    id INTEGER PRIMARY KEY AUTOINCREMENT,
    sensor_id TEXT NOT NULL,
    measured_at_utc TEXT NOT NULL,
    temp_c REAL NOT NULL
);
```

検索用に `(sensor_id, measured_at_utc DESC)` のインデックスを作成します。

## 注意事項

- REST API は既定で全インターフェースに公開されます。本番ネットワークではファイアウォール、IP制限、または認証を追加してください。
- `dotnet publish` の出力先はプロジェクト設定で `TemperatureMonitor/publish/` に固定しています。
- `bin/`、`obj/`、SQLite DB、インストール用スクリプトなどの生成物は Git 管理対象外です。
