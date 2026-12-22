using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace ArctisOledDisplay;

public sealed class Settings
{
    public static readonly string DefaultPath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ArctisOledDisplay", "settings.json");

    /// <summary>GIFs put here join the screensaver.</summary>
    public static readonly string GifFolder = Path.Combine(Path.GetDirectoryName(DefaultPath)!, "gifs");

    /// <summary>How long the Claude page stays when a limit is news.</summary>
    public int AlertSeconds { get; set; } = 20;

    /// <summary>How long a page picked with the keyboard stays.</summary>
    public int BrowseSeconds { get; set; } = 30;

    /// <summary>"tr", "en", or "auto" to follow Windows.</summary>
    public string Language { get; set; } = "auto";

    [JsonIgnore]
    public Texts Texts => Texts.For(Language, CultureInfo.CurrentUICulture, CultureInfo.CurrentCulture);

    public bool ShowClaude { get; set; } = true;
    public bool ShowMusic { get; set; } = true;
    public bool Screensaver { get; set; } = true;

    /// <summary>The screensaver starts after this long without mouse or keyboard.</summary>
    public int ScreensaverMinutes { get; set; } = 5;

    public static Settings Load(string path)
    {
        Settings s;
        try { s = JsonSerializer.Deserialize<Settings>(File.ReadAllText(path)) ?? new(); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { s = new(); }
        s.AlertSeconds = Math.Clamp(s.AlertSeconds, 3, 3600);
        s.BrowseSeconds = Math.Clamp(s.BrowseSeconds, 3, 3600);
        s.ScreensaverMinutes = Math.Clamp(s.ScreensaverMinutes, 1, 240);
        return s;
    }

    public void Save(string path)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        File.WriteAllText(path, JsonSerializer.Serialize(this, new JsonSerializerOptions { WriteIndented = true }));
    }
}
