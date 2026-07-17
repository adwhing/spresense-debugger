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
                    var settings = JsonSerializer.Deserialize<AppSettings>(json) ?? new AppSettings();
                    var savedVersion = GetSavedVersion(json);

                    if (savedVersion < AppSettings.CurrentSettingsVersion)
                    {
                        Migrate(settings);
                        Save(settings);
                    }

                    return settings;
                }
            }
            catch { /* use defaults */ }
            return new AppSettings();
        }

        private static int GetSavedVersion(string json)
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.TryGetProperty(nameof(AppSettings.SettingsVersion), out var version)
                && version.TryGetInt32(out var value)
                    ? value
                    : 1;
        }

        private static void Migrate(AppSettings settings)
        {
            const string legacyProductionUrl = "https://personaapi.minidenden.com";
            const string spresenseProductionUrl = "https://spresense-api.minidenden.com";

            if (string.Equals(
                settings.ApiBaseUrl.TrimEnd('/'),
                legacyProductionUrl,
                StringComparison.OrdinalIgnoreCase))
            {
                settings.ApiBaseUrl = spresenseProductionUrl;
            }

            settings.SettingsVersion = AppSettings.CurrentSettingsVersion;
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
