using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace SpresenseDebugger.Services
{
    public class SerialService
    {
        private SerialPort? _port;
        private CancellationTokenSource? _cts;

        public bool IsConnected => _port?.IsOpen == true;

        public event EventHandler<string>? DataReceived;
        public event EventHandler<string>? ErrorOccurred;

        public static List<string> GetPortNames()
        {
            var ports = SerialPort.GetPortNames()
                .OrderBy(p => int.TryParse(p.Replace("COM", ""), out var n) ? n : 0)
                .ToArray();

            var friendlyNames = TryGetFriendlyNames();

            return ports.Select(p =>
            {
                return friendlyNames.TryGetValue(p, out var friendly)
                    ? $"{p} - {friendly}"
                    : p;
            }).ToList();
        }

        private static Dictionary<string, string> TryGetFriendlyNames()
        {
            var result = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                using var searcher = new System.Management.ManagementObjectSearcher(
                    "SELECT Name FROM Win32_PnPEntity WHERE Name LIKE '%(COM%)'");
                foreach (System.Management.ManagementObject obj in searcher.Get())
                {
                    var name = obj["Name"]?.ToString();
                    if (name == null) continue;
                    var m = Regex.Match(name, @"\(COM(\d+)\)$");
                    if (!m.Success) continue;
                    var port = $"COM{m.Groups[1].Value}";
                    var friendly = name[..name.LastIndexOf('(')].Trim();
                    result[port] = friendly;
                }
            }
            catch { /* WMI not available — ignore */ }
            return result;
        }

        public void Connect(string portName, int baudRate)
        {
            _port = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One)
            {
                NewLine      = "\n",
                Encoding     = System.Text.Encoding.UTF8,
                ReadTimeout  = 2000,
                WriteTimeout = 2000,
            };
            _port.Open();

            _cts = new CancellationTokenSource();
            _ = ReadLoopAsync(_cts.Token);
        }

        public void Disconnect()
        {
            _cts?.Cancel();
            _cts = null;
            try { _port?.Close(); } catch { }
            _port?.Dispose();
            _port = null;
        }

        private async Task ReadLoopAsync(CancellationToken ct)
        {
            await Task.Run(() =>
            {
                while (!ct.IsCancellationRequested)
                {
                    try
                    {
                        if (_port == null || !_port.IsOpen) break;
                        var line = _port.ReadLine().TrimEnd('\r', '\n');
                        if (!string.IsNullOrWhiteSpace(line))
                            DataReceived?.Invoke(this, line);
                    }
                    catch (TimeoutException)
                    {
                        // Normal read timeout — keep looping
                    }
                    catch (OperationCanceledException)
                    {
                        break;
                    }
                    catch (Exception ex) when (!ct.IsCancellationRequested)
                    {
                        ErrorOccurred?.Invoke(this, ex.Message);
                        break;
                    }
                    catch
                    {
                        // ct was cancelled while exception was thrown
                        break;
                    }
                }
            }, CancellationToken.None);
        }
    }
}
