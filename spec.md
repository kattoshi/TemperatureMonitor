# 温度計測デバイス

- 試験環境
- デバイス: DS18B20 温度センサー
- net10 でこのデバイスで計測した温度を連続表示したい

## DS18B20 と Raspberry Pi 3 の接続

### 配線

DS18B20 は 3 本足（VDD, GND, DQ）の 1-Wire デジタル温度センサー。パラサイト給電も可能だが、
まずは通常の 3 線接続（外部給電モード）で進める。

| DS18B20 ピン | 接続先 (Raspberry Pi 3 GPIO) |
| --- | --- |
| VDD (電源) | 3.3V (Pin 1) |
| GND | GND (Pin 6 など) |
| DQ (データ) | GPIO4 (Pin 7) |
線カラー（赤：VCC、黄：DATA、黒：GND）

- DQ - 3.3V 間に 4.7kΩ のプルアップ抵抗を必ず入れる。
- GPIO4 は 1-Wire インターフェースのデフォルトピン（`dtoverlay=w1-gpio` 使用時）。

### Raspberry Pi OS 側の設定

1. `raspi-config` で 1-Wire インターフェースを有効化する。
   ```bash
   sudo raspi-config
   # Interface Options -> 1-Wire -> Enable
   ```
   もしくは `/boot/config.txt`（Bookworm 以降は `/boot/firmware/config.txt`）に以下を追記。
   ```
   dtoverlay=w1-gpio
   ```
2. 再起動後、カーネルモジュールを読み込む。
   ```bash
   sudo modprobe w1-gpio
   sudo modprobe w1-therm
   ```
3. センサーが認識されているか確認する。
   ```bash
   ls /sys/bus/w1/devices/
   # 28-xxxxxxxxxxxx というディレクトリが表示されればOK
   ```
4. 計測値を確認する。
   ```bash
   cat /sys/bus/w1/devices/28-xxxxxxxxxxxx/w1_slave
   # 末尾の t=xxxxx が温度(℃ x1000)
   ```

### 次のステップ

- 上記で温度が読めることを確認後、.NET 10 アプリから `w1_slave` を読み取り、
  連続表示する処理を実装する。
