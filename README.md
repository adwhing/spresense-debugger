<p align="center">
  <img src="SpresenseDebugger/Assets/spresense-debugger-icon.png" width="96" alt="Spresense Sensor Debugger icon">
</p>

# Spresense Sensor Debugger

SPRESENSEなどのシリアルデバイスからセンサー値を受信し、内容の可視化とバックエンドAPIへの転送を行うWindows GUIアプリです。JSON Linesの受信確認、API疎通、最新データの取得、通信ログの保存を1画面で行えます。

[![Latest Release](https://img.shields.io/github/v/release/adwhing/spresense-debugger?display_name=tag)](https://github.com/adwhing/spresense-debugger/releases/latest)
![Platform](https://img.shields.io/badge/platform-Windows%2010%2F11-0078D4)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)

> [!NOTE]
> 本プロジェクトはコミュニティ製の開発支援ツールであり、Sony Group CorporationおよびSPRESENSE公式プロジェクトとは関係ありません。

## できること

- COMポートとBaud rateを選択してシリアルデータを受信
- Raw Serial Log、パース件数、エラー件数をリアルタイム表示
- Pressure、GSR、脈拍、加速度、温度などを見やすく表示
- 受信した値を任意の互換APIへ単発または自動送信
- 握手開始（`handshake: 0→1`）の3秒後にCaptureを1回だけ自動送信
- APIのHealth、最新センサー値、最新Capture値を取得
- API URL、Device ID、Timeout、Throttleなどの設定を保存
- シリアルログとAPIログをファイルへ保存

実機がない場合は、姉妹ツールの[Spresense Device Simulator](https://github.com/adwhing/spresense-simulator)からテストデータを送信できます。

```mermaid
flowchart LR
    DEVICE[SPRESENSE / Simulator]
    DBG[Spresense Sensor Debugger]
    API[互換バックエンドAPI]
    VIEW[Web UI / API Client]

    DEVICE -->|JSON Lines over Serial| DBG
    DBG -->|POST /api/sensor| API
    DBG -->|GET health / latest| API
    API --> VIEW
```

## ダウンロード

1. [GitHub Releases](https://github.com/adwhing/spresense-debugger/releases/latest)から最新の`win-x64.zip`をダウンロードします。
2. ZIPを任意のフォルダーへ展開します。
3. `SpresenseDebugger.exe`を起動します。

配布EXEは64-bit Windows向けの自己完結型です。.NET Runtimeを別途インストールする必要はありません。

> [!IMPORTANT]
> 現在の配布EXEにはコード署名がありません。Windows SmartScreenが表示された場合は、配布元とReleaseのSHA-256チェックサムを確認したうえで実行してください。

## API送信に関する重要事項

API Base URLの初期値は、プロジェクトが運用する次の公開サービスです。

```text
https://spresense-api.minidenden.com
```

`Send Once`または`Auto Send`を実行すると、受信したセンサーデータがこの外部サービスへ送信されます。サービス運用者の許可なく負荷試験、連続送信、機密情報を含むデータの送信を行わないでください。ローカル開発ではAPI URLを`http://localhost:8000`など、自分が管理する互換サーバーへ変更してください。

> [!WARNING]
> `capture_flag: 1`を本番APIへ送信すると、Persona画像生成が起動します。`Capture after 3s`を有効にすると、握手開始ごとに画像生成が起動します。意図した送信先であることを確認してから有効にしてください。

## クイックスタート

### 1. シリアルデバイスを接続する

SPRESENSEをUSBシリアルとしてPCへ接続します。Simulatorを使う場合は、[com0com](https://sourceforge.net/projects/com0com/)などで仮想COMペアを作成します。

```text
Simulator -- COM10 <==== virtual serial cable ====> COM11 -- Debugger
```

### 2. Debuggerで受信する

1. `Refresh`を押してCOMポート一覧を更新します。
2. 対象のCOM Portを選びます。
3. Baud Rateを選びます。標準設定は`115200`です。
4. `Connect`を押します。
5. Raw Serial Logへ`RX`行が表示され、Live Valuesが更新されることを確認します。

標準通信設定:

```text
Baud rate : 115200
Data bits : 8
Parity    : None
Stop bits : 1
Encoding  : UTF-8
Line end  : LF (\n)
```

### 3. APIへ送信する

1. API URLへ、自分が利用を許可されているAPIのBase URLを入力します。
2. `Test Health`を押し、`200 OK`になることを確認します。
3. シリアルデータを1件以上受信します。
4. `Send Once`を押します。
5. API LogのPOST先、HTTPステータス、レスポンスを確認します。

継続的に転送する場合は`Auto Send`を有効にします。ThrottleはAPIへの最短送信間隔です。送信先のレート制限と用途に合わせて設定してください。

### 4. API上の値を確認する

- `Fetch Latest`: `GET /api/sensor/latest`
- `Fetch Capture`: `GET /api/sensor/latest-capture`

プロジェクトのPersona画面を利用する権限がある場合は、[spresense-persona.minidenden.com](https://spresense-persona.minidenden.com/)でも本番APIの最新値を確認できます。

## 対応API

API URLにはBase URLを指定します。アプリは以下のパスを自動的に付加します。

| 操作 | Method | Path |
| --- | --- | --- |
| Test Health | GET | `/health` |
| Send Once / Auto Send | POST | `/api/sensor` |
| Fetch Latest | GET | `/api/sensor/latest` |
| Fetch Capture | GET | `/api/sensor/latest-capture` |

候補として登録されているBase URL:

| Base URL | 説明 |
| --- | --- |
| `https://spresense-api.minidenden.com` | 現行のProduction。初期値 |
| `https://personaapi.minidenden.com` | 旧Production／Raspberry Piテスト版 |
| `http://localhost:8000` | ローカル開発用 |

ComboBoxは編集可能なため、同じエンドポイント仕様を持つ任意のBase URLを入力できます。

## シリアル入力フォーマット

1行を1レコードとするUTF-8のJSON Lines形式です。

```json
{"handshake":1,"duration_s":0.4,"fsr":0.66,"gsr":1.00,"bpm":63,"acc":0.038,"temp":33.8}
```

| 実機フィールド | APIフィールド | 型 | 内容 |
| --- | --- | --- | --- |
| `handshake` | `handshake_active` | integer | 握手状態。`0`／`1`をbooleanへ変換 |
| `duration_s` | `duration_s` | number | 現在の握手継続時間（秒） |
| `fsr` | `pressure` | number | FSR圧力値 |
| `gsr` | `gsr` | number | 皮膚電気反応 |
| `bpm` | `pulse_bpm` | number/null | 脈拍。`null`なら`pulse_valid: false` |
| `acc` | `accel` | number | 加速度・動き量 |
| `temp` | `temperature` | number | 温度（°C） |

Debuggerは実機フィールドをAPIフィールドへ正規化し、`timestamp`と`device_id`をPC側の値で補完します。旧形式の`pressure`、`pulse_bpm`、`accel`、`temperature`、`handshake_active`、`pulse_valid`も後方互換として受け付けます。実機JSONLには`capture_flag`がないため、通常受信だけでPersona画像生成が起動することはありません。

## 設定とログ

設定は次のファイルへ保存されます。

```text
%APPDATA%\MiNiDenden\SpresenseDebugger\settings.json
```

保存対象には、前回のCOM Port、Baud Rate、API URL、Device ID、Timeout、Throttle、Auto Send、Capture after 3sが含まれます。パスワードやAPIキーを保存する仕組みはありません。

画面下部の`Save Log`から、シリアルログとAPIログをテキストファイルへ保存できます。ログにはセンサー値、送信先URL、APIレスポンスが含まれるため、公開Issueへ添付する前に機密情報を削除してください。

## Captureの確認

### 握手開始から3秒後に自動送信する

1. API URLと`Test Health`の結果を確認します。
2. `Capture after 3s`をオンにします。
3. Debuggerが`handshake: 0`を受信した後、`handshake: 1`を受信する状態にします。
4. API Logへ予約メッセージが表示され、3秒後に`capture_flag: 1`を含むPOSTが1回だけ送信されることを確認します。
5. `Fetch Capture`で送信値を確認します。

初回受信が`handshake: 1`の場合は発火しません。必ず受信中に観測した`0→1`だけを対象にします。送信時にはその時点の最新センサー値を使い、`capture_flag`だけを一時的に`1`へ上書きします。その後の通常送信へ`1`は残りません。待機中に設定をオフにするか、切断・通信エラー・アプリ終了が発生すると予約をキャンセルします。設定の初期値はオフです。

### `capture_flag`を手動送信する

1. `Auto Send`をオフにします。
2. `capture_flag: 1`のデータを1件受信します。
3. `Send Once`を1回だけ押します。
4. `Fetch Capture`で直近のCapture値を確認します。
5. 次の送信データでは`capture_flag`を`0`へ戻します。

本番APIではPersona画像生成を伴うため、通常データより応答や画面反映に時間がかかる場合があります。

## トラブルシューティング

- **COMポートが表示されない:** デバイスマネージャーで認識状態を確認し、`Refresh`を押します。必要に応じてUSBシリアルドライバーを確認します。
- **Access denied:** Tera Termなど、別のアプリが同じポートを開いていないか確認します。
- **Connectedだが受信しない:** Baud rate、8-N-1、UTF-8、LF終端を送信側と一致させます。
- **Parse Errorsが増える:** Raw Serial Logを確認し、1行に1つのJSONオブジェクトが送られているか確認します。
- **APIがNetwork Error／Timeout:** Base URL、ネットワーク、`/health`、Timeout設定を確認します。
- **Debuggerには値が出るがAPIへ届かない:** シリアル受信とAPI送信は別操作です。`Send Once`または`Auto Send`を実行し、API Logを確認します。
- **Capture after 3sが発火しない:** 機能をオンにしたうえで、Debuggerが`handshake: 0`を受信してから`handshake: 1`へ変化したことをRaw Serial Logで確認します。

不具合は[GitHub Issues](https://github.com/adwhing/spresense-debugger/issues)へ、再現手順・OS・アプリのバージョンを添えて報告してください。センサーデータやAPIレスポンスに個人情報・機密情報が含まれないよう注意してください。

## ソースから実行する

必要環境:

- Windows 10/11 x64
- .NET 10 SDK

```powershell
git clone https://github.com/adwhing/spresense-debugger.git
cd spresense-debugger\SpresenseDebugger
dotnet restore
dotnet run
```

Releaseビルド:

```powershell
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true
```

## リリース

`v`で始まるタグをpushすると、GitHub ActionsがWindows向け単一EXEをビルドし、ZIPとSHA-256チェックサムをGitHub Releaseへ登録します。

```powershell
git tag v1.0.0
git push origin v1.0.0
```

## ライセンス

このプロジェクトは[MIT License](LICENSE)で公開されています。
