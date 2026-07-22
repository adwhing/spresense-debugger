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
        public double? DurationSeconds { get; set; }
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

                var pulseBpm = TryGetDouble(node, "pulse_bpm", "bpm");
                var pulseValid = TryGetBool(node, "pulse_valid");
                if (pulseValid == null && HasProperty(node, "bpm"))
                    pulseValid = pulseBpm.HasValue;

                return new SensorData
                {
                    Timestamp       = node["timestamp"]?.GetValue<string>(),
                    DeviceId        = node["device_id"]?.GetValue<string>(),
                    Pressure        = TryGetDouble(node, "pressure", "fsr"),
                    Gsr             = TryGetDouble(node, "gsr"),
                    PulseBpm        = pulseBpm,
                    PulseValid      = pulseValid,
                    Accel           = TryGetDouble(node, "accel", "acc"),
                    Temperature     = TryGetDouble(node, "temperature", "temp"),
                    DurationSeconds = TryGetDouble(node, "duration_s"),
                    HandshakeActive = TryGetBool(node, "handshake_active", "handshake"),
                    CaptureFlag     = TryGetInt(node, "capture_flag"),
                };
            }
            catch
            {
                return null;
            }
        }

        private static bool HasProperty(JsonNode root, string key) =>
            root is JsonObject obj && obj.ContainsKey(key);

        private static JsonNode? FindNode(JsonNode root, params string[] keys)
        {
            if (root is not JsonObject obj) return null;
            foreach (var key in keys)
            {
                if (obj.TryGetPropertyValue(key, out var node)) return node;
            }
            return null;
        }

        private static double? TryGetDouble(JsonNode root, params string[] keys)
        {
            var node = FindNode(root, keys);
            if (node == null) return null;
            try { return node.GetValue<double>(); }
            catch { return null; }
        }

        private static bool? TryGetBool(JsonNode root, params string[] keys)
        {
            var node = FindNode(root, keys);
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
