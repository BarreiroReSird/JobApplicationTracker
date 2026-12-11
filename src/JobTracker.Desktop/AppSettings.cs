using System.IO;
using System.Text.Json;

namespace JobTracker.Desktop;

public class AppSettings
{
    private static string SettingsFile => AppPaths.DataFile("settings.json");

    public int GhostInactiveDays { get; set; } = 60;

    public string GridTextAlignment { get; set; } = "Left";

    public string GridSort { get; set; } = "LastUpdatedAt";

    public string GridDensity { get; set; } = "Comfortable";

    public string ColorPalette { get; set; } = ThemePalette.Original;

    public int BackupMaxCount { get; set; } = 15;

    public static AppSettings Load()
    {
        if (!File.Exists(SettingsFile))
        {
            return new AppSettings();
        }

        try
        {
            var settings = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile)) ?? new AppSettings();
            return Normalize(settings);
        }
        catch
        {
            return new AppSettings();
        }
    }

    private static AppSettings Normalize(AppSettings settings)
    {
        settings.GridTextAlignment = settings.GridTextAlignment switch
        {
            "Center" or "Right" => settings.GridTextAlignment,
            _ => "Left"
        };
        settings.GridSort = settings.GridSort switch
        {
            "CompanyName" or "AppliedAt" or "LastUpdatedAt" => settings.GridSort,
            _ => "LastUpdatedAt"
        };
        settings.GridDensity = settings.GridDensity == "Compact" ? "Compact" : "Comfortable";
        settings.ColorPalette = ThemePalette.Names.Contains(settings.ColorPalette)
            ? settings.ColorPalette
            : ThemePalette.Original;
        settings.BackupMaxCount = settings.BackupMaxCount is >= 1 and <= 999
            ? settings.BackupMaxCount
            : 15;
        return settings;
    }

    public void Save()
    {
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
