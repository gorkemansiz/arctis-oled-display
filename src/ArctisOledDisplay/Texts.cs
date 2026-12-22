using System.Globalization;

namespace ArctisOledDisplay;

/// <summary>Everything the app says, once per language. A new language is one more instance here and one line in <see cref="For"/>.</summary>
public sealed class Texts
{
    // On the hub: keep these short, half a screen is about ten letters.
    public required CultureInfo Culture { get; init; }
    public required string DateFormat { get; init; }
    public required string PercentFormat { get; init; }
    public required string DayUnit { get; init; }
    public required string HourUnit { get; init; }
    public required string MinuteUnit { get; init; }
    public required string FiveHours { get; init; }
    public required string Week { get; init; }
    public required string Stale { get; init; }
    public required string Muted { get; init; }
    public required string Connected { get; init; }
    public required string Disconnected { get; init; }

    // In the tray menu.
    public required string HubPaused { get; init; }
    public required string HubOnline { get; init; }
    public required string HubWaiting { get; init; }
    public required string ClaudeCurrent { get; init; }
    public required string ClaudeWaiting { get; init; }
    public required string ClaudeBilled { get; init; }
    public required string ClaudeFailed { get; init; }
    public required string BrowseKeys { get; init; }
    public required string BrowseKeysTaken { get; init; }
    public required string Pause { get; init; }
    public required string ClaudeScreen { get; init; }
    public required string MusicScreen { get; init; }
    public required string Screensaver { get; init; }
    public required string StartWithWindows { get; init; }
    public required string Automatic { get; init; }
    public required string OpenGifFolder { get; init; }
    public required string Exit { get; init; }
    public required string SaveFailed { get; init; }
    public required string FolderFailed { get; init; }

    public static readonly Texts Turkish = new()
    {
        Culture = CultureInfo.GetCultureInfo("tr-TR"),
        DateFormat = "d MMMM dddd",
        PercentFormat = "%{0}",
        DayUnit = "g",
        HourUnit = "s",
        MinuteUnit = "dk",
        FiveHours = "5 saat",
        Week = "Hafta",
        Stale = "eski",
        Muted = "Sessiz",
        Connected = "Bağlandı",
        Disconnected = "Ayrıldı",
        HubPaused = "Hub: duraklatıldı",
        HubOnline = "Hub: bağlı",
        HubWaiting = "Hub: SteelSeries GG bekleniyor",
        ClaudeCurrent = "Claude: güncel ({0})",
        ClaudeWaiting = "Claude: bekleniyor",
        ClaudeBilled = "Claude: durduruldu, /usage artık ücretsiz değil",
        ClaudeFailed = "Claude: okunamadı, terminalde \"claude auth login\" dene",
        BrowseKeys = "Sayfa gez: Ctrl+Alt+Sol / Sağ",
        BrowseKeysTaken = "Ctrl+Alt+Sol / Sağ başka bir programda",
        Pause = "Duraklat",
        ClaudeScreen = "Claude sayfası",
        MusicScreen = "Şarkı sayfası",
        Screensaver = "Ekran koruyucu",
        StartWithWindows = "Windows ile başlat",
        Automatic = "Otomatik",
        OpenGifFolder = "GIF klasörünü aç",
        Exit = "Çıkış",
        SaveFailed = "Ayarlar kaydedilemedi: ",
        FolderFailed = "Klasör açılamadı: ",
    };

    public static readonly Texts English = new()
    {
        Culture = CultureInfo.GetCultureInfo("en-US"),
        DateFormat = "dddd, MMM d",
        PercentFormat = "{0}%",
        DayUnit = "d",
        HourUnit = "h",
        MinuteUnit = "m",
        FiveHours = "5 hours",
        Week = "Week",
        Stale = "outdated",
        Muted = "Muted",
        Connected = "Connected",
        Disconnected = "Disconnected",
        HubPaused = "Hub: paused",
        HubOnline = "Hub: connected",
        HubWaiting = "Hub: waiting for SteelSeries GG",
        ClaudeCurrent = "Claude: up to date ({0})",
        ClaudeWaiting = "Claude: waiting",
        ClaudeBilled = "Claude: stopped, /usage is no longer free",
        ClaudeFailed = "Claude: not readable, try \"claude auth login\" in a terminal",
        BrowseKeys = "Switch screens: Ctrl+Alt+Left / Right",
        BrowseKeysTaken = "Ctrl+Alt+Left / Right is used by another program",
        Pause = "Pause",
        ClaudeScreen = "Claude screen",
        MusicScreen = "Music screen",
        Screensaver = "Screensaver",
        StartWithWindows = "Start with Windows",
        Automatic = "Automatic",
        OpenGifFolder = "Open GIF folder",
        Exit = "Exit",
        SaveFailed = "Could not save the settings: ",
        FolderFailed = "Could not open the folder: ",
    };

    /// <summary>
    /// The chosen language, else the one Windows uses. Many people run Windows in English with their own
    /// country's formats, so either of the two being Turkish is enough.
    /// </summary>
    public static Texts For(string? language, CultureInfo display, CultureInfo region) => language switch
    {
        "tr" => Turkish,
        "en" => English,
        _ => display.TwoLetterISOLanguageName == "tr" || region.TwoLetterISOLanguageName == "tr" ? Turkish : English,
    };
}
