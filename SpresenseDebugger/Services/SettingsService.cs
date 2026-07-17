using System;
using System.IO;
using System.Text.Json;
using SpresenseDebugger.Models;

namespace SpresenseDebugger.Services
{
    public class SettingsService
    {
        private static readonly string SettingsPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "MiNiDenden", "SpresenseDebugger", "settings.json");

        private static readonly JsonSerializerOptions _opts =
            new() { WriteIndented = true };

        public AppSettings Load()
        {
            try
            {
                if (File.Exists(SettingsPath))
                {
                    var json = File.ReadAllText(SettingsPath);
                    return JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                }
            }
            catch { /* use defaults */ }
            return new AppSettings();
        }

        public void Save(AppSettings settings)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(SettingsPath)!);
                File.WriteAllText(SettingsPath, JsonSerializer.Serialize(settings, _opts));
            }
            catch { /* silently ignore save failures */ }
        }
    }
}
