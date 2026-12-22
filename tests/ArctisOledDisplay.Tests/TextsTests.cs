using System.Globalization;
using ArctisOledDisplay.Data;
using ArctisOledDisplay.Pages;

namespace ArctisOledDisplay.Tests;

public class TextsTests
{
    [Theory]
    [InlineData("auto", "en-US", "tr-TR", "tr")] // English Windows set up for Turkey
    [InlineData("auto", "tr-TR", "en-US", "tr")]
    [InlineData("auto", "en-US", "en-GB", "en")]
    [InlineData("auto", "de-DE", "de-DE", "en")]
    [InlineData("tr", "en-US", "en-US", "tr")]
    [InlineData("en", "tr-TR", "tr-TR", "en")]
    [InlineData("klingon", "de-DE", "de-DE", "en")] // a typo in the file behaves like auto
    [InlineData(null, "tr-TR", "tr-TR", "tr")]
    public void Language_follows_the_setting_then_windows(string? setting, string display, string region, string expected) =>
        Assert.Same(expected == "tr" ? Texts.Turkish : Texts.English,
            Texts.For(setting, CultureInfo.GetCultureInfo(display), CultureInfo.GetCultureInfo(region)));

    [Theory]
    [InlineData(0, 2, "2m")]
    [InlineData(4, 2, "4h 02m")]
    [InlineData(49, 0, "2d 1h")]
    public void Remaining_time_is_short_english(int h, int m, string text) =>
        Assert.Equal(text, ClaudePage.Remaining(new TimeSpan(h, m, 0), Texts.English));

    [Fact]
    public void Percent_sign_goes_where_the_language_puts_it()
    {
        var w = new UsageWindow(42, null);
        Assert.Equal("42%", ClaudePage.Percent(w, DateTimeOffset.UnixEpoch, Texts.English));
        Assert.Equal("%42", ClaudePage.Percent(w, DateTimeOffset.UnixEpoch, Texts.Turkish));
    }

    [Fact]
    public void No_text_is_missing_or_left_untranslated()
    {
        foreach (var p in typeof(Texts).GetProperties().Where(p => p.PropertyType == typeof(string)))
        {
            string tr = (string)p.GetValue(Texts.Turkish)!, en = (string)p.GetValue(Texts.English)!;
            Assert.False(string.IsNullOrWhiteSpace(tr) || string.IsNullOrWhiteSpace(en), p.Name);
            Assert.NotEqual(tr, en);
        }
    }
}
