namespace ArctisOledDisplay.Tests;

public sealed class SettingsTests : IDisposable
{
    readonly string dir = Path.Combine(Path.GetTempPath(), "arctis-oled-test-" + Guid.NewGuid().ToString("N"));
    string FilePath => Path.Combine(dir, "settings.json");
    public void Dispose() { if (Directory.Exists(dir)) Directory.Delete(dir, true); }

    [Fact]
    public void Saved_settings_come_back()
    {
        new Settings { ShowMusic = false, BrowseSeconds = 45 }.Save(FilePath);
        var s = Settings.Load(FilePath);
        Assert.False(s.ShowMusic);
        Assert.Equal(45, s.BrowseSeconds);
        Assert.True(s.ShowClaude);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("{ broken")]
    [InlineData("null")]
    public void Missing_or_broken_file_gives_defaults(string? content)
    {
        Directory.CreateDirectory(dir);
        if (content != null) File.WriteAllText(FilePath, content);
        Assert.Equal(30, Settings.Load(FilePath).BrowseSeconds);
    }

    [Fact]
    public void Silly_durations_are_brought_into_range()
    {
        new Settings { AlertSeconds = 0, BrowseSeconds = 99999, ScreensaverMinutes = 0 }.Save(FilePath);
        var s = Settings.Load(FilePath);
        Assert.Equal((3, 3600, 1), (s.AlertSeconds, s.BrowseSeconds, s.ScreensaverMinutes));
    }
}
