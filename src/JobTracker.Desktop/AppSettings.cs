using System.IO;
using System.Text.Json;

namespace JobTracker.Desktop;

public class AppSettings
{
    private const string SettingsFile = "settings.json";

    public int GhostInactiveDays { get; set; } = 21;

    public static AppSettings Load()
    {
        if (!File.Exists(SettingsFile))
        {
            return new AppSettings();
        }

        try
        {
            return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFile)) ?? new AppSettings();
        }
        catch
        {
            return new AppSettings();
        }
    }

    public void Save()
    {
        File.WriteAllText(SettingsFile, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
