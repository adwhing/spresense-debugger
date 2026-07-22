using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using SpresenseDebugger.Models;
using SpresenseDebugger.Services;

namespace SpresenseDebugger
{
    public partial class MainWindow : Window
    {
        private readonly SerialService   _serial   = new();
        private readonly ApiService      _api      = new();
        private readonly SettingsService _settings = new();

        private SensorData? _lastData;
        private DateTime    _lastRxTime      = DateTime.MinValue;
        private DateTime    _lastApiSendTime = DateTime.MinValue;
        private int _lineCount   = 0;
        private int _parsedCount = 0;
        private int _errorCount  = 0;

        private readonly DispatcherTimer _statusTimer = new();
        private AppSettings _cfg = new();

        private const int MaxLogLines = 1000;
        private int _serialLogLines = 0;
        private int _apiLogLines    = 0;

        private static readonly JsonSerializerOptions _jsonPretty =
            new() { WriteIndented = true };

        // ─────────────────────────────────────────────────────────────
        // Initialisation
        // ─────────────────────────────────────────────────────────────

        public MainWindow()
        {
            InitializeComponent();

            _cfg = _settings.Load();
            ApplySettings();
            RefreshPorts();

            _serial.DataReceived  += OnSerialDataReceived;
            _serial.ErrorOccurred += OnSerialError;

            _statusTimer.Interval = TimeSpan.FromSeconds(1);
            _statusTimer.Tick    += StatusTimer_Tick;
            _statusTimer.Start();

            Closing += (_, _) => { SaveSettings(); _serial.Disconnect(); _statusTimer.Stop(); };

            CmbApiUrl.SelectionChanged += (_, _) => UpdateEndpointPreview();
            CmbApiUrl.AddHandler(System.Windows.Controls.TextBox.TextChangedEvent,
                new System.Windows.Controls.TextChangedEventHandler((_, _) => UpdateEndpointPreview()));
            UpdateEndpointPreview();
        }

        private void ApplySettings()
        {
            CmbBaudRate.ItemsSource  = new[] { 9600, 19200, 38400, 57600, 115200, 230400 };
            CmbBaudRate.SelectedItem = _cfg.BaudRate;

            CmbApiUrl.ItemsSource = new[]
            {
                "https://spresense-api.minidenden.com",
                "https://personaapi.minidenden.com",
                "http://localhost:8000",
            };
            CmbApiUrl.Text = _cfg.ApiBaseUrl;

            TxtDeviceId.Text   = _cfg.DeviceId;
            TxtTimeout.Text    = _cfg.RequestTimeoutSeconds.ToString();
            TxtThrottle.Text   = _cfg.SendThrottleMs.ToString();
            ChkAutoSend.IsChecked = _cfg.AutoSend;
        }

        private void SaveSettings()
        {
            _cfg.ApiBaseUrl            = CmbApiUrl.Text.Trim();
            _cfg.DeviceId              = TxtDeviceId.Text.Trim();
            _cfg.AutoSend              = ChkAutoSend.IsChecked == true;
            if (int.TryParse(TxtTimeout.Text, out var t))  _cfg.RequestTimeoutSeconds = t;
            if (int.TryParse(TxtThrottle.Text, out var th)) _cfg.SendThrottleMs = th;
            if (CmbBaudRate.SelectedItem is int baud)       _cfg.BaudRate = baud;
            if (CmbComPort.SelectedItem is string port)
                _cfg.LastComPort = port.Split(' ')[0];
            _settings.Save(_cfg);
        }

        // ─────────────────────────────────────────────────────────────
        // Connection panel
        // ─────────────────────────────────────────────────────────────

        private void RefreshPorts()
        {
            var ports = SerialService.GetPortNames();
            CmbComPort.ItemsSource = ports;
            if (ports.Count > 0)
            {
                var last = _cfg.LastComPort ?? "";
                var found = ports.Find(p => p.StartsWith(last, StringComparison.OrdinalIgnoreCase));
                CmbComPort.SelectedItem = found ?? ports[0];
            }
        }

        private void BtnRefreshPorts_Click(object sender, RoutedEventArgs e) => RefreshPorts();

        private void BtnConnect_Click(object sender, RoutedEventArgs e)
        {
            if (CmbComPort.SelectedItem is not string portDisplay)
            {
                MessageBox.Show("COM ポートを選択してください。", "接続エラー",
                    MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }

            var portName = portDisplay.Split(' ')[0];
            var baudRate = CmbBaudRate.SelectedItem as int? ?? 115200;

            try
            {
                _serial.Connect(portName, baudRate);

                BtnConnect.IsEnabled    = false;
                BtnDisconnect.IsEnabled = true;
                CmbComPort.IsEnabled    = false;
                CmbBaudRate.IsEnabled   = false;

                _lastRxTime  = DateTime.MinValue;
                _lineCount   = 0;
                _parsedCount = 0;
                _errorCount  = 0;
                UpdateCounts();

                SetConnectionStatus("Connected", Colors.Green);
                AppendSerialLog($"[{Ts()}] Connected to {portName} at {baudRate} baud");
            }
            catch (Exception ex)
            {
                SetConnectionStatus("Error", Colors.OrangeRed);
                TxtLastError.Text = ex.Message;
                AppendSerialLog($"[{Ts()}] ERROR: {ex.Message}");
            }
        }

        private void BtnDisconnect_Click(object sender, RoutedEventArgs e)
        {
            _serial.Disconnect();
            RestoreConnectionControls();
            SetConnectionStatus("Disconnected", Color.FromRgb(0xaa, 0xaa, 0xaa));
            AppendSerialLog($"[{Ts()}] Disconnected");
        }

        private void RestoreConnectionControls()
        {
            BtnConnect.IsEnabled    = true;
            BtnDisconnect.IsEnabled = false;
            CmbComPort.IsEnabled    = true;
            CmbBaudRate.IsEnabled   = true;
        }

        // ─────────────────────────────────────────────────────────────
        // Serial data handling
        // ─────────────────────────────────────────────────────────────

        private void OnSerialDataReceived(object? sender, string line)
        {
            Dispatcher.InvokeAsync(() =>
            {
                _lineCount++;
                _lastRxTime = DateTime.Now;
                TxtLastRx.Text    = _lastRxTime.ToString("HH:mm:ss.fff");
                TxtLastRawRx.Text = _lastRxTime.ToString("yyyy-MM-dd HH:mm:ss.fff");
                UpdateCounts();

                AppendSerialLog($"[{Ts()}] RX {line}");

                var data = SensorData.TryParse(line);
                if (data != null)
                {
                    _parsedCount++;
                    TxtLastParsedRx.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
                    UpdateCounts();

                    _lastData = data;
                    UpdateLiveValues(data);
                    UpdatePayloadPreview(data);

                    if (ChkAutoSend.IsChecked == true)
                    {
                        var throttle = int.TryParse(TxtThrottle.Text, out var ms) ? ms : 1000;
                        if ((DateTime.Now - _lastApiSendTime).TotalMilliseconds >= throttle)
                            _ = SendToApiAsync(data);
                    }
                }
                else
                {
                    _errorCount++;
                    UpdateCounts();
                    AppendSerialLog($"[{Ts()}] Parse error: invalid JSON '{TruncateStr(line, 80)}'");
                }
            });
        }

        private void OnSerialError(object? sender, string error)
        {
            Dispatcher.InvokeAsync(() =>
            {
                SetConnectionStatus("Error", Colors.OrangeRed);
                TxtLastError.Text = error;
                AppendSerialLog($"[{Ts()}] ERROR: {error}");
                RestoreConnectionControls();
            });
        }

        // ─────────────────────────────────────────────────────────────
        // Live values
        // ─────────────────────────────────────────────────────────────

        private void UpdateLiveValues(SensorData d)
        {
            TxtPressure.Text    = d.Pressure?.ToString("F2") ?? "-";
            TxtGsr.Text         = d.Gsr?.ToString("F2") ?? "-";
            TxtPulseBpm.Text    = d.PulseBpm?.ToString("0") ?? "-";
            TxtAccel.Text       = d.Accel?.ToString("F2") ?? "-";
            TxtTemperature.Text = d.Temperature?.ToString("F1") ?? "-";
            TxtDurationSeconds.Text = d.DurationSeconds?.ToString("F1") ?? "-";
            TxtCaptureFlag.Text = d.CaptureFlag?.ToString() ?? "-";
            TxtDeviceIdValue.Text = !string.IsNullOrWhiteSpace(d.DeviceId)
                ? d.DeviceId
                : TxtDeviceId.Text.Trim();
            TxtTimestamp.Text = d.Timestamp ?? UtcTimestamp();

            SetBooleanValue(TxtPulseValid, d.PulseValid);
            SetBooleanValue(TxtHandshakeActive, d.HandshakeActive);
        }

        private static void SetBooleanValue(System.Windows.Controls.TextBlock textBlock, bool? value)
        {
            textBlock.Text = value.HasValue ? (value.Value ? "YES" : "NO") : "-";
            textBlock.Foreground = new SolidColorBrush(value == true ? Colors.LimeGreen : Colors.Gray);
        }

        private void UpdatePayloadPreview(SensorData d)
        {
            var payload = BuildPayload(d);
            TxtCurrentPayload.Text = JsonSerializer.Serialize(payload);
        }

        // ─────────────────────────────────────────────────────────────
        // API operations
        // ─────────────────────────────────────────────────────────────

        private Dictionary<string, object?> BuildPayload(SensorData d)
        {
            return new Dictionary<string, object?>
            {
                ["timestamp"]        = d.Timestamp ?? UtcTimestamp(),
                ["device_id"]        = !string.IsNullOrWhiteSpace(d.DeviceId) ? d.DeviceId : TxtDeviceId.Text.Trim(),
                ["pressure"]         = d.Pressure,
                ["gsr"]              = d.Gsr,
                ["pulse_bpm"]        = d.PulseBpm,
                ["pulse_valid"]      = d.PulseValid,
                ["accel"]            = d.Accel,
                ["temperature"]      = d.Temperature,
                ["duration_s"]       = d.DurationSeconds,
                ["handshake_active"] = d.HandshakeActive,
                ["capture_flag"]     = d.CaptureFlag,
            };
        }

        private async Task SendToApiAsync(SensorData data)
        {
            _lastApiSendTime = DateTime.Now;

            var baseUrl  = CmbApiUrl.Text.TrimEnd('/');
            var timeout  = int.TryParse(TxtTimeout.Text, out var t) ? t : 5;
            var payload  = BuildPayload(data);
            var sendUrl  = $"{baseUrl}/api/sensor";

            AppendApiLog($"[{Ts()}] POST {sendUrl}");
            AppendApiLog($"[{Ts()}] REQ  {JsonSerializer.Serialize(payload)}");

            var (status, body) = await _api.PostSensorAsync(sendUrl, payload, TimeSpan.FromSeconds(timeout));

            TxtLastApiSend.Text   = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");
            TxtLastApiStatus.Text = status;
            TxtLastApiStatus.Foreground = status.StartsWith("2")
                ? new SolidColorBrush(Colors.Green)
                : new SolidColorBrush(Colors.OrangeRed);

            AppendApiLog($"[{Ts()}] {status}");
            AppendApiLog($"[{Ts()}] RES  {TruncateStr(body, 500)}");

            if (!status.StartsWith("2"))
                TxtLastError.Text = $"API {status}";
        }

        private async void BtnTestHealth_Click(object sender, RoutedEventArgs e)
        {
            var url     = $"{CmbApiUrl.Text.TrimEnd('/')}/health";
            var timeout = int.TryParse(TxtTimeout.Text, out var t) ? t : 5;

            AppendApiLog($"[{Ts()}] GET {url}");
            var (status, body) = await _api.GetAsync(url, TimeSpan.FromSeconds(timeout));
            TxtLastApiStatus.Text = status;
            TxtLastApiStatus.Foreground = status.StartsWith("2")
                ? new SolidColorBrush(Colors.Green)
                : new SolidColorBrush(Colors.OrangeRed);
            AppendApiLog($"[{Ts()}] {status}");
            AppendApiLog($"[{Ts()}] RES  {body}");
        }

        private async void BtnSendOnce_Click(object sender, RoutedEventArgs e)
        {
            if (_lastData == null)
            {
                MessageBox.Show("まだセンサーデータを受信していません。\nSpresense を接続して受信を開始してください。",
                    "送信エラー", MessageBoxButton.OK, MessageBoxImage.Warning);
                return;
            }
            await SendToApiAsync(_lastData);
        }

        private async void BtnFetchLatest_Click(object sender, RoutedEventArgs e)
        {
            await FetchApiEndpointAsync("/api/sensor/latest");
        }

        private async void BtnFetchLatestCapture_Click(object sender, RoutedEventArgs e)
        {
            await FetchApiEndpointAsync("/api/sensor/latest-capture");
        }

        private async Task FetchApiEndpointAsync(string endpoint)
        {
            var url     = $"{CmbApiUrl.Text.TrimEnd('/')}{endpoint}";
            var timeout = int.TryParse(TxtTimeout.Text, out var t) ? t : 5;

            AppendApiLog($"[{Ts()}] GET {url}");
            var (status, body) = await _api.GetAsync(url, TimeSpan.FromSeconds(timeout));
            TxtLastApiStatus.Text = status;
            TxtLastApiStatus.Foreground = status.StartsWith("2")
                ? new SolidColorBrush(Colors.Green)
                : new SolidColorBrush(Colors.OrangeRed);
            AppendApiLog($"[{Ts()}] {status}");
            AppendApiLog($"[{Ts()}] RES  {body}");
        }

        private void ChkAutoSend_Changed(object sender, RoutedEventArgs e) { /* handled inline */ }

        // ─────────────────────────────────────────────────────────────
        // Status timer
        // ─────────────────────────────────────────────────────────────

        private void StatusTimer_Tick(object? sender, EventArgs e)
        {
            if (!_serial.IsConnected) return;

            if (_lastRxTime == DateTime.MinValue)
            {
                SetConnectionStatus("Connected", Colors.Green);
            }
            else if ((DateTime.Now - _lastRxTime).TotalSeconds <= 3)
            {
                SetConnectionStatus("Receiving", Colors.LimeGreen);
            }
            else
            {
                SetConnectionStatus("Silent", Colors.Orange);
            }
        }

        private void SetConnectionStatus(string text, Color color)
        {
            TxtConnectionStatus.Text = text;
            TxtSerialStatus.Text     = text;
            StatusIndicator.Fill     = new SolidColorBrush(color);
        }

        // ─────────────────────────────────────────────────────────────
        // Log helpers
        // ─────────────────────────────────────────────────────────────

        private void AppendSerialLog(string line)
        {
            if (++_serialLogLines > MaxLogLines)
            {
                TrimLog(TxtSerialLog, 200);
                _serialLogLines -= 200;
            }
            TxtSerialLog.AppendText(line + Environment.NewLine);
            TxtSerialLog.ScrollToEnd();
        }

        private void AppendApiLog(string line)
        {
            if (++_apiLogLines > MaxLogLines)
            {
                TrimLog(TxtApiLog, 200);
                _apiLogLines -= 200;
            }
            TxtApiLog.AppendText(line + Environment.NewLine);
            TxtApiLog.ScrollToEnd();
        }

        private static void TrimLog(System.Windows.Controls.TextBox tb, int dropLines)
        {
            var text = tb.Text;
            var idx  = 0;
            for (int i = 0; i < dropLines; i++)
            {
                var next = text.IndexOf('\n', idx);
                if (next < 0) break;
                idx = next + 1;
            }
            tb.Text = idx > 0 ? text[idx..] : text;
        }

        private void BtnClearSerialLog_Click(object sender, RoutedEventArgs e)
        {
            TxtSerialLog.Clear();
            _serialLogLines = 0;
        }

        private void BtnClearApiLog_Click(object sender, RoutedEventArgs e)
        {
            TxtApiLog.Clear();
            _apiLogLines = 0;
        }

        private void BtnSaveLog_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new Microsoft.Win32.SaveFileDialog
            {
                FileName    = $"spresense-debugger-{DateTime.Now:yyyyMMdd-HHmmss}.log",
                DefaultExt  = ".log",
                Filter      = "Log files (*.log)|*.log|Text files (*.txt)|*.txt|All files (*.*)|*.*",
            };
            if (dlg.ShowDialog() != true) return;

            var sb = new StringBuilder();
            sb.AppendLine("=== Spresense Sensor Debugger Log ===");
            sb.AppendLine($"Saved at : {DateTime.Now:yyyy-MM-dd HH:mm:ss}");
            sb.AppendLine($"API URL  : {CmbApiUrl.Text}");
            sb.AppendLine($"Device ID: {TxtDeviceId.Text}");
            sb.AppendLine();
            sb.AppendLine("=== Serial Log ===");
            sb.AppendLine(TxtSerialLog.Text);
            sb.AppendLine("=== API Log ===");
            sb.AppendLine(TxtApiLog.Text);

            File.WriteAllText(dlg.FileName, sb.ToString(), Encoding.UTF8);
            MessageBox.Show($"ログを保存しました:\n{dlg.FileName}", "保存完了",
                MessageBoxButton.OK, MessageBoxImage.Information);
        }

        // ─────────────────────────────────────────────────────────────
        // UI helpers
        // ─────────────────────────────────────────────────────────────

        private void UpdateCounts()
        {
            TxtLineCount.Text   = _lineCount.ToString();
            TxtParsedCount.Text = _parsedCount.ToString();
            TxtErrorCount.Text  = _errorCount.ToString();
        }

        private void UpdateEndpointPreview()
        {
            var base_ = CmbApiUrl.Text.TrimEnd('/');
            TxtEndpointPreview.Text = $"{base_}/api/sensor";
        }

        private static string Ts() => DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss.fff");

        private static string UtcTimestamp() =>
            DateTime.UtcNow.ToString("yyyy-MM-ddTHH:mm:ss.fffZ");

        private static string TruncateStr(string s, int max) =>
            s.Length <= max ? s : s[..max] + "…";
    }
}
