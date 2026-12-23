using System.IO;
using System.Text.Json;
using System.Text.Json.Serialization;
using MiniOSD.Models;

namespace MiniOSD.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true,
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly object _saveLock = new();

    public string SettingsPath { get; } = Path.Combine(AppContext.BaseDirectory, "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                var defaults = new AppSettings();
                defaults.Normalize();
                Save(defaults);
                return defaults;
            }

            string json = File.ReadAllText(SettingsPath);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            settings.Normalize();
            return settings;
        }
        catch
        {
            var fallback = new AppSettings();
            fallback.Normalize();
            return fallback;
        }
    }

    public void Save(AppSettings settings)
    {
        lock (_saveLock)
        {
            try
            {
                settings.Normalize();
                string json = JsonSerializer.Serialize(settings, JsonOptions);
                string tempPath = SettingsPath + ".tmp";
                File.WriteAllText(tempPath, json);
                File.Move(tempPath, SettingsPath, overwrite: true);
            }
            catch
            {
                // Ignore transient write errors (e.g. read-only directory); keep running in memory.
            }
        }
    }
}
