using System.Text.Json;
using System.Text.Json.Nodes;

namespace SpresenseDebugger.Models
{
    public class SensorData
    {
        public string? DeviceId { get; set; }
        public double? Pressure { get; set; }
        public double? Gsr { get; set; }
        public double? PulseBpm { get; set; }
        public bool? PulseValid { get; set; }
        public double? Accel { get; set; }
        public double? Temperature { get; set; }
        public bool? HandshakeActive { get; set; }
        public int? CaptureFlag { get; set; }
        public string? Timestamp { get; set; }

        public static SensorData? TryParse(string line)
        {
            if (string.IsNullOrWhiteSpace(line)) return null;

            try
            {
                var node = JsonNode.Parse(line.Trim());
                if (node == null) return null;

                return new SensorData
                {
                    Timestamp       = node["timestamp"]?.GetValue<string>(),
                    DeviceId        = node["device_id"]?.GetValue<string>(),
                    Pressure        = TryGetDouble(node, "pressure"),
                    Gsr             = TryGetDouble(node, "gsr"),
                    PulseBpm        = TryGetDouble(node, "pulse_bpm"),
                    PulseValid      = TryGetBool(node, "pulse_valid"),
                    Accel           = TryGetDouble(node, "accel"),
                    Temperature     = TryGetDouble(node, "temperature"),
                    HandshakeActive = TryGetBool(node, "handshake_active"),
                    CaptureFlag     = TryGetInt(node, "capture_flag"),
                };
            }
            catch
            {
                return null;
            }
        }

        private static double? TryGetDouble(JsonNode root, string key)
        {
            var node = root[key];
            if (node == null) return null;
            try { return node.GetValue<double>(); }
            catch { return null; }
        }

        private static bool? TryGetBool(JsonNode root, string key)
        {
            var node = root[key];
            if (node == null) return null;
            try
            {
                return node.GetValueKind() switch
                {
                    JsonValueKind.True   => true,
                    JsonValueKind.False  => false,
                    JsonValueKind.Number => node.GetValue<int>() != 0,
                    JsonValueKind.String => node.GetValue<string>().ToLowerInvariant() is "true" or "1",
                    _                   => null,
                };
            }
            catch { return null; }
        }

        private static int? TryGetInt(JsonNode root, string key)
        {
            var node = root[key];
            if (node == null) return null;
            try { return node.GetValue<int>(); }
            catch { return null; }
        }
    }
}
