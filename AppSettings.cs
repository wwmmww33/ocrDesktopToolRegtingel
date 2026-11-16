using System.Text.Json;

namespace OCRSnip;

/// <summary>Small per-user settings persisted to %AppData%\OCRSnip\settings.json.</summary>
internal sealed class AppSettings
{
    /// <summary>"system", "dark" or "light".</summary>
    public string Theme { get; set; } = "system";

    /// <summary>0 = Arabic + English, 1 = Arabic, 2 = English.</summary>
    public int LanguageIndex { get; set; }

    private static string FilePath => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "OCRSnip", "settings.json");

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(FilePath))
                return JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(FilePath)) ?? new AppSettings();
        }
        catch
        {
            // corrupted or unreadable settings: fall back to defaults
        }
        return new AppSettings();
    }

    public void Save()
    {
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FilePath)!);
            File.WriteAllText(FilePath, JsonSerializer.Serialize(this));
        }
        catch
        {
            // settings are a convenience; never crash over them
        }
    }
}
