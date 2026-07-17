# Spresense Sensor Debugger

Windows 11 デスクトップアプリ。Spresense からシリアルでセンサー値を受け取り、`personaapi` に送信するデバッグツール。

## 必要な環境

| ツール | 用途 |
|---|---|
| .NET 10 SDK | ビルド・実行・publish |
| VSCode (任意) | コード編集 |

## セットアップと起動

```powershell
cd C:\XServer\spresense-debugger\SpresenseDebugger
dotnet restore
dotnet run
```

## パッケージバージョンが解決できない場合

`System.IO.Ports` または `System.Management` のバージョンエラーが出た場合、最新バージョンに更新する。

```powershell
dotnet add package System.IO.Ports
dotnet add package System.Management
```

## 配布ビルド (自己完結型 exe)

ビルド済みZIPは [GitHub Releases](https://github.com/adwhing/spresense-debugger/releases) からダウンロードできます。ZIP内の `SpresenseDebugger.exe` は自己完結型のため、利用するWindows PCへ.NET Runtimeを別途インストールする必要はありません。

### GitHub ActionsによるRelease

`v` で始まるタグをpushすると、GitHub ActionsがWindows向け単一EXEをビルドし、ZIPとSHA-256チェックサムをGitHub Releaseへ自動登録します。

```powershell
git tag v1.0.0
git push origin v1.0.0
```

Release Assets:

```text
SpresenseDebugger-v1.0.0-win-x64.zip
SpresenseDebugger-v1.0.0-win-x64.zip.sha256
```

### ローカルでのpublish

```powershell
cd C:\XServer\spresense-debugger\SpresenseDebugger
dotnet publish -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true `
  -p:IncludeNativeLibrariesForSelfExtract=true
```

出力先: `bin\Release\net10.0-windows\win-x64\publish\SpresenseDebugger.exe`

配布物は `SpresenseDebugger.exe` 単体。相手 PC に .NET Runtime は不要。

## 画面の使い方

1. **Refresh** を押して COM ポート一覧を更新する
2. Spresense が接続されている COM ポートと Baud rate (115200) を選ぶ
3. **Connect** を押す
4. Raw Serial Log に受信データが流れていることを確認する
5. API URLで `https://spresense-api.minidenden.com` を選び、`Test Health` で疎通を確認する
6. `Send Once` で手動送信、または `Auto Send` をオンにして自動送信する
7. `Fetch Latest` で API サーバー側の最新値を確認する
8. `capture_flag: 1` の送信後、`Fetch Capture` で直近のcapture値を確認する
9. ログは `Save Log` でファイルに保存できる

## API送信先

| 名前 | Base URL | 用途 |
|---|---|---|
| 新Production（既定） | `https://spresense-api.minidenden.com` | Spresense本番用 |
| Production（旧） | `https://personaapi.minidenden.com` | Raspberry Piテスト版 |
| Local | `http://localhost:8000` | ローカル開発用 |

新Productionでは `capture_flag: 1` を送ると、サーバー側でペルソナ画像生成が自動的にトリガーされます。直近のcapture値は `GET /api/sensor/latest-capture`、画面では `Fetch Capture` で確認できます。

旧バージョンで `https://personaapi.minidenden.com` が保存されている場合は、初回起動時に新Productionへ自動移行します。移行後もAPI URL候補から旧Productionを明示的に選択できます。

## Spresense 側の通信仕様

```
Baud rate : 115200
Data bits : 8
Parity    : None
Stop bits : 1
Encoding  : UTF-8
Line end  : \n
```

送信フォーマット (JSON Lines, 1行1レコード):

```json
{"timestamp":"2026-07-17T14:30:00.123Z","device_id":"glove_01","pressure":0.72,"gsr":0.41,"pulse_bpm":78,"pulse_valid":true,"accel":0.35,"temperature":34.8,"handshake_active":true,"capture_flag":0}
```

`device_id` と `timestamp` が省略された場合は、アプリ側で画面の Device ID と UTC 現在時刻を補完する。

## 設定保存先

`%APPDATA%\MiNiDenden\SpresenseDebugger\settings.json`

## プロジェクト構成

```
SpresenseDebugger/
├── SpresenseDebugger.csproj
├── App.xaml / App.xaml.cs
├── MainWindow.xaml / MainWindow.xaml.cs
├── Models/
│   ├── SensorData.cs        -- センサーデータ + JSON パーサー
│   └── AppSettings.cs       -- 永続化設定
└── Services/
    ├── SerialService.cs      -- シリアル通信
    ├── ApiService.cs         -- HTTP (POST/GET)
    └── SettingsService.cs    -- 設定の読み書き
```
