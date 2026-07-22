# Spresense Sensor Debugger for Windows

## 目的

Spresense 開発チームが遠方にいて実機の Raspberry Pi と接続確認できないため、Windows 11 PC 上で Spresense からセンサー値を受け取り、既存の API サーバーへ送信できるデバッグ用デスクトップアプリを作成する。

本番想定の構成:

```text
Spresense -> Raspberry Pi -> personaapi
```

デバッグ時の構成:

```text
Spresense -> Windows 11 PC -> personaapi
```

Windows アプリは Raspberry Pi の代替送信機として動作し、Spresense 側の出力形式、通信安定性、API 連携、送信値の妥当性を確認できるようにする。

## 既存 API サーバー

対象ソース:

```text
C:\XServer\personaapi
```

API フレームワーク:

```text
FastAPI
```

本番 URL:

```text
https://personaapi.minidenden.com
```

ローカル開発 URL:

```text
http://localhost:8000
```

センサー API:

```http
POST /api/sensor
GET /api/sensor/latest
```

ヘルスチェック:

```http
GET /health
```

## 現在の API ペイロード

`C:\XServer\personaapi\app\models.py` の `SensorDataRequest` では、現在以下の JSON を受け取る。

```json
{
  "timestamp": "2026-07-17T14:30:00.123Z",
  "device_id": "glove_01",
  "pressure": 0.72,
  "gsr": 0.41,
  "pulse_bpm": 78,
  "pulse_valid": true,
  "accel": 0.35,
  "temperature": 34.8,
  "handshake_active": true,
  "capture_flag": 0
}
```

項目:

| Field | Type | Required | Description |
| --- | --- | --- | --- |
| `timestamp` | string/null | No | Spresense または PC 側で付与する UTC 時刻。ISO 8601 形式。 |
| `device_id` | string/null | No | グローブ端末 ID。未指定時は画面設定値を使用。 |
| `pressure` | number/null | No | 圧力センサー値。 |
| `gsr` | number/null | No | 皮膚電気反応のセンサー値。 |
| `pulse_bpm` | number/null | No | 心拍数（bpm）。 |
| `pulse_valid` | boolean/null | No | 心拍値が有効かどうか。 |
| `accel` | number/null | No | 加速度・動き量。 |
| `temperature` | number/null | No | 温度（°C）。 |
| `handshake_active` | boolean/null | No | ハンドシェイク状態。 |
| `capture_flag` | integer/null | No | キャプチャフラグ。 |

API レスポンス例:

```json
{
  "ok": true,
  "latest": {
    "timestamp": "2026-07-17T14:30:00.123Z",
    "device_id": "glove_01",
    "pressure": 0.72,
    "gsr": 0.41,
    "pulse_bpm": 78,
    "pulse_valid": true,
    "accel": 0.35,
    "temperature": 34.8,
    "handshake_active": true,
    "capture_flag": 0
  }
}
```

## 注意点: Raspberry Pi 送信側との差分

`C:\XServer\raspberrypi\send_sensor.py` は、現状では以下のような別ペイロードを送信する実装になっている。

```json
{
  "deviceId": "raspi-001",
  "cpuTemperature": 42.3,
  "brightness": 68.0,
  "roomTemperature": 26.3,
  "humidity": 61,
  "battery": 100,
  "co2": 720,
  "timestamp": "2026-06-30T10:00:00Z"
}
```

一方、`personaapi` 側は現在 `pressure`, `gsr`, `pulse_bpm`, `pulse_valid`, `accel`, `temperature`, `handshake_active`, `capture_flag` を扱う。

そのため、本デバッグアプリではまず `personaapi` の現行仕様に合わせる。必要であれば別途、Raspberry Pi 側の送信ペイロードまたは API サーバー側のモデルを本番センサー仕様に合わせて統一する。

## アプリの役割

Windows デバッグアプリは以下を行う。

1. Spresense が接続された COM ポートを選択する。
2. シリアル通信を開始、停止する。
3. Spresense から受信したセンサー値を画面に表示する。
4. 受信値を API ペイロードへ変換する。
5. `POST /api/sensor` に送信する。
6. 送信結果、HTTP ステータス、レスポンス本文を表示する。
7. `GET /api/sensor/latest` で API サーバー側の最新値を確認する。
8. 通信ログを保存できるようにする。

## 推奨技術スタック

Windows 11 のデバッグ用途では、以下を推奨する。

```text
.NET 10 C# WPF
```

開発環境は Visual Studio なしで、VSCode と `dotnet` CLI で完結させる。

理由:

- Windows 11 でネイティブな画面付きデスクトップアプリを作りやすい。
- `System.IO.Ports.SerialPort` で COM ポート通信ができる。
- `HttpClient` で API 送信ができる。
- `dotnet new`, `dotnet run`, `dotnet publish` で開発と配布ビルドを進められる。
- 単体 exe 化しやすく、相手チームに配布しやすい。
- デバッグツールとしてフォーム、ログ、設定保存を作りやすい。

想定開発ツール:

| Tool | Purpose |
| --- | --- |
| .NET 10 SDK | ビルド、実行、publish。 |
| VSCode | コード編集、ターミナル実行、簡易デバッグ。 |
| C# Dev Kit または C# 拡張 | C# 補完、診断、デバッグ支援。 |
| PowerShell | `dotnet` CLI 実行。 |

Visual Studio は必須にしない。`.sln` は作成してもよいが、操作は CLI を正とする。

初期作成コマンド案:

```powershell
cd C:\XServer\spresense-debugger
dotnet new wpf -n SpresenseDebugger -f net10.0-windows
cd .\SpresenseDebugger
dotnet add package System.IO.Ports
dotnet run
```

配布ビルド案:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true
```

配布方針:

相手チームには Visual Studio、.NET SDK、.NET Runtime のインストールを求めず、原則としてビルド済みの exe を渡すだけで使える形にする。

推奨配布物:

```text
SpresenseDebugger.exe
```

実務上は、簡単な手順書を添えて zip で渡す。

```text
SpresenseDebugger-win-x64.zip
  SpresenseDebugger.exe
  README.txt
```

`README.txt` には以下だけを書く。

- Spresense を USB 接続する。
- `SpresenseDebugger.exe` を起動する。
- COM ポートを選ぶ。
- `Connect` を押す。
- 値が表示されたら `Send once` または `Auto send` を使う。

配布時の注意:

- 自己完結型 exe として publish するため、相手 PC に .NET Runtime は不要。
- コード署名していない exe は、初回起動時に Windows SmartScreen の警告が出る可能性がある。
- COM ポートアクセスは通常管理者権限なしで動く。
- Spresense が USB シリアルとして認識されない場合は、相手 PC 側で USB シリアルドライバが必要になる可能性がある。
- WPF の single-file exe は内部的に一時展開される場合があるが、利用者は exe を起動するだけでよい。

代替案:

| Option | Pros | Cons |
| --- | --- | --- |
| .NET 10 WPF | Windows 向けに堅実。VSCode と CLI で作れる。配布しやすい。 | Windows 専用。 |
| .NET 10 WinUI 3 | Windows 11 らしい UI を作れる。 | VSCode/CLI だけだと WPF より初期構築が重い。 |
| Python + PySide6 | 既存 Python 資産と相性がよい。 | 配布時の exe 化と依存管理が少し重い。 |
| Electron | UI は作りやすい。 | デバッグツールとしてはサイズが大きい。 |

## 画面仕様

メイン画面は 1 画面構成とする。デバッグ用途なので、Spresense から値が来ているか、最後にいつ受信したか、API へ送れたかを一目で確認できることを優先する。

推奨レイアウト:

```text
┌──────────────────────────────────────────────────────────────┐
│ Connection                  │ API Settings                    │
│ COM / baud / connect        │ base URL / device / send buttons│
├─────────────────────────────┴────────────────────────────────┤
│ Live Status                                                   │
│ receiving indicator / last RX / last API status / latest JSON │
├──────────────────────────────────────────────────────────────┤
│ Live Values                                                   │
│ pressure / gsr / pulse / accel / temperature / status flags  │
├─────────────────────────────┬────────────────────────────────┤
│ Raw Serial Log              │ API Log                         │
└─────────────────────────────┴────────────────────────────────┘
```

### Connection

項目:

- COM ポート一覧
- Baud rate
- Refresh ports
- Connect
- Disconnect
- 接続状態
- 最終受信時刻
- 受信行数
- パース成功数
- パース失敗数
- 受信中インジケーター

初期値:

| Setting | Default |
| --- | --- |
| Baud rate | `115200` |
| Data bits | `8` |
| Parity | `None` |
| Stop bits | `1` |
| Newline | `\n` |

COM ポート一覧には、取得できる場合はデバイス名も表示する。

表示例:

```text
COM3 - USB Serial Device
COM5 - Spresense
```

接続状態は最低限以下を区別する。

| State | Description |
| --- | --- |
| Disconnected | 未接続。 |
| Connected | COM ポートを開いている。 |
| Receiving | 直近 3 秒以内に有効なデータを受信した。 |
| Silent | 接続中だが直近 3 秒以上データが来ていない。 |
| Error | 接続または読み取りエラー。 |

### API Settings

項目:

- API Base URL
- Device ID
- Request timeout
- Auto send
- Send interval throttle
- Test health
- Send once
- Fetch latest
- Fetch latest capture

初期値:

| Setting | Default |
| --- | --- |
| API Base URL | `https://spresense-api.minidenden.com` |
| Device ID | `glove_01` |
| Request timeout | `5` seconds |
| Auto send | Off |
| Send interval throttle | `1000` ms |

API Base URL は画面から切り替えられるようにする。

候補:

| Name | URL |
| --- | --- |
| New Production (Spresense) | `https://spresense-api.minidenden.com` |
| Production (Raspberry Pi test) | `https://personaapi.minidenden.com` |
| Local | `http://localhost:8000` |

`POST /api/sensor` の完全 URL は、画面上で確認できるようにする。

```text
https://spresense-api.minidenden.com/api/sensor
```

新Productionでは `capture_flag: 1` の受信時にペルソナ画像生成を自動的にトリガーする。直近のcapture値は `GET /api/sensor/latest-capture` で取得し、画面の `Fetch Capture` から確認できる。

`Capture after 3s`が有効な場合は、実機の`handshake`を受信中に`0→1`の変化を検出し、3秒後の最新センサー値へ`capture_flag: 1`を一時的に付加して1回だけPOSTする。初回値が`1`の場合は発火しない。設定オフ、切断、通信エラー、終了時は待機中の送信をキャンセルする。既定値はオフとする。

### Live Status

Spresense と API の状態を短いステータスで表示する。

項目:

- Serial status
- Last raw receive time
- Last parsed receive time
- Last API send time
- Last API status code
- Last error
- Current payload preview

表示例:

```text
Serial: Receiving
Last RX: 2026-06-30 19:30:00.123
Last API: 200 OK at 2026-06-30 19:30:01.001
```

受信中インジケーターは、直近 3 秒以内にデータを受け取ったら `Receiving`、それ以上途切れたら `Silent` とする。

### Live Values

最新の受信値を表示する。

| Display | Source |
| --- | --- |
| Pressure | `pressure` |
| GSR | `gsr` |
| Pulse | `pulse_bpm` |
| Pulse valid | `pulse_valid` |
| Acceleration | `accel` |
| Temperature | `temperature` |
| Handshake | `handshake_active` |
| Capture flag | `capture_flag` |
| Device ID | `device_id`、なければ画面設定値 |
| Timestamp | 受信値、なければ PC 側現在時刻 |

### Raw Serial Log

シリアルから受け取った生データを時刻付きで表示する。

例:

```text
2026-07-17 23:30:00.123 RX {"timestamp":"2026-07-17T14:30:00.123Z","device_id":"glove_01","pressure":0.72,"gsr":0.41,"pulse_bpm":78,"pulse_valid":true,"accel":0.35,"temperature":34.8,"handshake_active":true,"capture_flag":0}
```

### API Log

API 送信と結果を表示する。

例:

```text
2026-06-30 19:30:01.001 POST https://personaapi.minidenden.com/api/sensor 200 OK
2026-06-30 19:30:01.002 RES {"ok":true,"latest":{...}}
```

## Spresense からの受信形式

まずは JSON Lines を標準形式とする。

1 行 1 レコード:

```json
{"handshake":0,"duration_s":0.0,"fsr":0.00,"gsr":1.00,"bpm":70,"acc":0.052,"temp":33.8}
```

改行:

```text
\n
```

受信例:

```text
{"handshake":0,"duration_s":0.0,"fsr":0.00,"gsr":1.00,"bpm":70,"acc":0.052,"temp":33.8}
{"handshake":1,"duration_s":0.2,"fsr":0.61,"gsr":1.00,"bpm":63,"acc":0.038,"temp":33.8}
{"handshake":1,"duration_s":0.4,"fsr":0.66,"gsr":1.00,"bpm":null,"acc":0.115,"temp":34.6}
```

Spresense 側には `device_id` と `timestamp` がないため、Windows アプリ側で補完する。旧APIフィールド名のJSONLも後方互換として受信する。

```json
{
  "timestamp": "2026-07-17T14:30:00.123Z",
  "device_id": "glove_01",
  "pressure": 0.72,
  "gsr": 0.41,
  "pulse_bpm": 78,
  "pulse_valid": true,
  "accel": 0.35,
  "temperature": 34.8,
  "duration_s": 0.4,
  "handshake_active": true,
  "capture_flag": null
}
```

## CSV 受信の暫定対応

Spresense 側で JSON 出力が難しい場合に備え、CSV も任意対応とする。

形式:

```text
pressure,gsr,pulse_bpm,pulse_valid,accel,temperature,handshake_active,capture_flag
```

例:

```text
0.72,0.41,78,true,0.35,34.8,true,0
```

CSV 対応は初期版では任意。基本は JSON Lines に統一する。

## ペイロード変換ルール

受信データから API 送信用 JSON を作る。

| API Field | Source | Rule |
| --- | --- | --- |
| `timestamp` | 受信値または PC 現在時刻 | 受信値がなければミリ秒付き UTC ISO 8601 を付与。 |
| `device_id` | 受信値または画面設定 | 受信値があれば優先。なければ画面の Device ID。 |
| `pressure` | `fsr`（旧形式では`pressure`） | number に変換できない場合は null。 |
| `gsr` | 受信値 | number に変換できない場合は null。 |
| `pulse_bpm` | `bpm`（旧形式では`pulse_bpm`） | numberまたはnull。 |
| `pulse_valid` | `bpm` | `bpm`がnumberならtrue、nullならfalse。旧形式の明示値も許容。 |
| `accel` | `acc`（旧形式では`accel`） | number に変換できない場合は null。 |
| `temperature` | `temp`（旧形式では`temperature`） | number に変換できない場合は null。 |
| `duration_s` | `duration_s` | 握手継続時間（秒）。 |
| `handshake_active` | `handshake`（旧形式では`handshake_active`） | `0/1`をbooleanへ変換。 |
| `capture_flag` | 実機入力なし | null。デバッグ拡張が明示された場合のみ整数値を転送。 |

変換後の例:

```json
{
  "timestamp": "2026-07-17T14:30:00.123Z",
  "device_id": "glove_01",
  "pressure": 0.72,
  "gsr": 0.41,
  "pulse_bpm": 78,
  "pulse_valid": true,
  "accel": 0.35,
  "temperature": 34.8,
  "duration_s": 0.4,
  "handshake_active": true,
  "capture_flag": null
}
```

## 送信モード

### Manual

受信した最新値を画面に表示し、ユーザーが `Send once` を押したときだけ送信する。

用途:

- 初回接続確認
- API ペイロード確認
- 相手チームとの通話中の手動確認

### Auto

シリアル受信ごとに API 送信する。

ただし送信頻度が高すぎる場合に備え、`Send interval throttle` で最短送信間隔を設ける。

例:

```text
1000 ms より短い間隔では送らない
```

用途:

- 連続計測
- 長時間安定性確認
- API 最新値の追従確認

## エラー処理

### シリアル接続エラー

表示する内容:

- COM ポートが開けない
- デバイスが切断された
- ボーレート不一致の可能性
- 読み取りタイムアウト

アプリはクラッシュせず、Disconnect 状態へ戻る。

### パースエラー

不正な JSON または CSV を受信した場合:

- Raw Serial Log に赤字または Error レベルで表示
- API 送信は行わない
- 最後に成功した値は保持する

例:

```text
Parse error: invalid JSON at line '{"pressure":0.72'
```

### API エラー

表示する内容:

- URL
- HTTP method
- HTTP status code
- response body
- exception message

代表例:

| Case | Handling |
| --- | --- |
| `200 OK` | 成功として API Log に記録。 |
| `422 Unprocessable Entity` | ペイロード不正。送信 JSON を表示。 |
| `500` | サーバー側エラー。レスポンス本文を表示。 |
| Timeout | タイムアウトとして API Log に記録。 |
| DNS/Network error | 接続失敗として API Log に記録。 |

## 設定保存

以下をユーザー設定として保存する。

- 最後に選択した COM ポート
- Baud rate
- API Base URL
- Device ID
- Request timeout
- Auto send
- Send interval throttle

保存先案:

```text
%APPDATA%\MiNiDenden\SpresenseDebugger\settings.json
```

## ログ保存

アプリ画面からログを保存できるようにする。

保存形式:

```text
UTF-8 text
```

ファイル名例:

```text
spresense-debugger-20260630-193000.log
```

ログ内容:

- アプリ起動時刻
- 設定値
- シリアル接続、切断
- Raw serial data
- Parsed payload
- API request
- API response
- Error details

## 最初の実装範囲

初期版で実装するもの:

1. .NET 10 C# WPF デスクトップアプリの雛形
2. COM ポート一覧取得
3. COM 接続、切断
4. JSON Lines の受信
5. 受信中インジケーター、最終受信時刻、受信行数の表示
6. 最新値表示
7. 手動送信
8. Auto send
9. `GET /health`
10. `GET /api/sensor/latest`
11. Raw Serial Log と API Log
12. 設定保存
13. VSCode 用の `README.md` と CLI 実行手順

初期版では後回しにするもの:

- CSV 受信
- グラフ表示
- インストーラー作成
- API 認証
- 複数デバイス同時接続
- Raspberry Pi 側との完全なプロトコル互換
- Visual Studio 前提のプロジェクト運用

## 動作確認手順

### API サーバー疎通

1. API Base URL に `https://spresense-api.minidenden.com` を設定する。
2. `Test health` を押す。
3. `200 OK` と `{"status":"ok"}` が表示されることを確認する。

### 手動送信

1. Spresense を Windows 11 PC に USB 接続する。
2. COM ポートを選択する。
3. `Connect` を押す。
4. Raw Serial Log に JSON Lines が出ることを確認する。
5. Live Values が更新されることを確認する。
6. `Send once` を押す。
7. API Log に `200 OK` が出ることを確認する。
8. `Fetch latest` を押し、送信値と一致することを確認する。

### Capture送信

1. `capture_flag: 1` を含むセンサーデータを受信する。
2. `Send once` を押すか、`Auto send` で新Productionへ送信する。
3. API Logに `200 OK` が出ることを確認する。
4. `Fetch Capture` を押す。
5. `GET /api/sensor/latest-capture` の値が送信したcapture値と一致することを確認する。

### 握手連動Capture送信

1. `Capture after 3s`をオンにする。
2. `handshake: 0`を受信させる。
3. `handshake: 1`へ変化させる。
4. API LogにCapture予約が表示されることを確認する。
5. 3秒後に`capture_flag: 1`のPOSTが1回だけ送信されることを確認する。
6. 後続の通常送信では`capture_flag: 1`が残らないことを確認する。
7. 3秒以内に設定をオフにした場合、POSTがキャンセルされることを確認する。

### 自動送信

1. `Auto send` をオンにする。
2. Spresense から連続送信する。
3. API Log に定期的に `200 OK` が出ることを確認する。
4. `GET /api/sensor/latest` の値が更新されることを確認する。

## Spresense チームへ渡す暫定仕様

Spresense 側は USB serial で以下の JSON を 1 行ずつ送信する。

```json
{"timestamp":"2026-07-17T14:30:00.123Z","device_id":"glove_01","pressure":0.72,"gsr":0.41,"pulse_bpm":78,"pulse_valid":true,"accel":0.35,"temperature":34.8,"handshake_active":true,"capture_flag":0}
```

通信設定:

```text
Baud rate: 115200
Data bits: 8
Parity: None
Stop bits: 1
Line ending: \n
Encoding: UTF-8
```

推奨送信周期:

```text
1 Hz
```

送信周期が 1 Hz より速い場合でも、Windows アプリ側で API 送信頻度を制限できるようにする。

## 未決事項

以下は実装前に確定したい。

| Topic | Current Assumption |
| --- | --- |
| Spresense の実センサー項目 | `handshake`, `duration_s`, `fsr`, `gsr`, `bpm`, `acc`, `temp` |
| Spresense からの通信方式 | USB serial |
| シリアル形式 | JSON Lines |
| 送信周期 | 1 Hz |
| API URL | `https://personaapi.minidenden.com` |
| API 認証 | なし |
| Windows アプリ技術 | .NET 10 C# WPF |
| 開発環境 | VSCode + `dotnet` CLI。Visual Studio は不要。 |

## 受け入れ条件

初期版は以下を満たせば完了とする。

1. Windows 11 PC で起動できる。
2. Spresense の COM ポートへ接続できる。
3. JSON Lines のセンサー値を受信できる。
4. 受信値を画面で確認できる。
5. Spresense から値が来ているかどうかを、受信中インジケーター、最終受信時刻、受信行数で確認できる。
6. COM ポートと baud rate を画面から選択できる。
7. `POST /api/sensor` に送信できる。
8. API 送信結果を画面で確認できる。
9. `GET /api/sensor/latest` で最新値を確認できる。
10. 通信失敗や JSON 不正でアプリが落ちない。
11. ログを保存できる。
12. Visual Studio なしで、VSCode と `dotnet` CLI だけでビルド、実行、publish できる。
13. publish 済みの自己完結型 exe を渡すだけで、.NET Runtime 未インストールの Windows 11 PC でも起動できる。
