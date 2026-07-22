namespace SpresenseDebugger.Models
{
    public class AppSettings
    {
        public const int CurrentSettingsVersion = 3;

        public int SettingsVersion { get; set; } = CurrentSettingsVersion;
        public string? LastComPort { get; set; }
        public int BaudRate { get; set; } = 115200;
        public string ApiBaseUrl { get; set; } = "https://spresense-api.minidenden.com";
        public string DeviceId { get; set; } = "glove_01";
        public int RequestTimeoutSeconds { get; set; } = 5;
        public bool AutoSend { get; set; } = false;
        public bool CaptureAfterHandshake { get; set; } = false;
        public int SendThrottleMs { get; set; } = 1000;
    }
}
