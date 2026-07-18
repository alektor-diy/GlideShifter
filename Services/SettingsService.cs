using System.Text;
using System.Text.Json;
using GlideShifter.Models;

namespace GlideShifter.Services;

internal sealed class SettingsService(LogService log)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly LogService _log = log;

    public string SettingsDirectory { get; } = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "GlideShifter");

    public string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    public AppSettings Load()
    {
        try
        {
            if (!File.Exists(SettingsPath))
            {
                var defaults = new AppSettings();
                Save(defaults);
                _log.Info("Default settings created.");
                return defaults;
            }

            var json = File.ReadAllText(SettingsPath, Encoding.UTF8);
            var settings = JsonSerializer.Deserialize<AppSettings>(json, JsonOptions) ?? new AppSettings();
            settings.Normalize();
            _log.Info("Settings loaded.");
            return settings;
        }
        catch (Exception ex)
        {
            _log.Error("Settings file is invalid. Defaults will be used.", ex);
            MessageBox.Show(
                "\u8a2d\u5b9a\u30d5\u30a1\u30a4\u30eb\u3092\u8aad\u307f\u8fbc\u3081\u306a\u304b\u3063\u305f\u305f\u3081\u3001\u521d\u671f\u5024\u3092\u4f7f\u7528\u3057\u307e\u3059\u3002",
                "GlideShifter",
                MessageBoxButtons.OK,
                MessageBoxIcon.Warning);
            return new AppSettings();
        }
    }

    public void Save(AppSettings settings)
    {
        settings.Normalize();
        Directory.CreateDirectory(SettingsDirectory);
        var json = JsonSerializer.Serialize(settings, JsonOptions);
        File.WriteAllText(SettingsPath, json, new UTF8Encoding(false));
        _log.Info("Settings saved.");
    }
}
