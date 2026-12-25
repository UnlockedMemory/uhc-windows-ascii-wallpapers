using System.Text.Json;

namespace UhcAsciiWallpapers;

public sealed class AppSettings
{
    public string Theme { get; set; } = "milkyway";
    public string Glyphs { get; set; } = "ascii";       // ascii | braille | blocks | katakana
    public string Scale { get; set; } = "normal";       // fine | normal | chunky
    public int Intensity { get; set; } = 100;           // 20..100
    public double Speed { get; set; } = 1.0;            // 0.25..2.5
    public int Fps { get; set; } = 30;                  // 15 | 30 | 60
    public bool Paused { get; set; } = false;
    public bool AutoPauseFullscreen { get; set; } = true;
    public bool StartWithWindows { get; set; } = false;
    public List<string> Favorites { get; set; } = new() { "milkyway", "quasar", "cyberrain", "northernpeaks" };

    public static string SettingsDir =>
        Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "UHC-ASCII-Wallpapers");

    public static string SettingsPath => Path.Combine(SettingsDir, "settings.json");

    private static readonly JsonSerializerOptions JsonOpts = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true
    };

    public static AppSettings Load()
    {
        try
        {
            if (File.Exists(SettingsPath))
            {
                var json = File.ReadAllText(SettingsPath);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json, JsonOpts);
                if (loaded != null)
                {
                    loaded.Normalize();
                    return loaded;
                }
            }
        }
        catch { }
        return new AppSettings();
    }

    public void Normalize()
    {
        if (string.IsNullOrWhiteSpace(Theme)) Theme = "milkyway";
        if (Glyphs is not ("ascii" or "braille" or "blocks" or "katakana")) Glyphs = "ascii";
        if (Scale is not ("fine" or "normal" or "chunky")) Scale = "normal";
        Intensity = Math.Clamp(Intensity, 20, 100);
        Speed = Math.Clamp(Speed, 0.25, 2.5);
        if (Fps is not (15 or 30 or 60)) Fps = 30;
        Favorites ??= new List<string>();
    }

    public void Save()
    {
        try
        {
            Normalize();
            Directory.CreateDirectory(SettingsDir);
            File.WriteAllText(SettingsPath, JsonSerializer.Serialize(this, JsonOpts));
        }
        catch { }
    }

    public string ToJson() => JsonSerializer.Serialize(this, JsonOpts);
}
