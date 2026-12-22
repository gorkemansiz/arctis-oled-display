using ArctisOledDisplay.Data;
using ArctisOledDisplay.Display;
using ArctisOledDisplay.Pages;

namespace ArctisOledDisplay.Tests;

public class PageTests
{
    static readonly DateTimeOffset T0 = new(2026, 12, 22, 10, 34, 0, TimeSpan.FromHours(3));
    static UsageSnapshot Usage(int session, int week, DateTimeOffset? at = null) =>
        new(new(session, T0.AddHours(4)), new(week, T0.AddDays(2)), at ?? T0);

    [Fact]
    public void Claude_page_is_skipped_without_data_or_when_switched_off()
    {
        Assert.False(new ClaudePage(() => null, new Settings()).IsAvailable(T0));
        Assert.True(new ClaudePage(() => Usage(1, 1), new Settings()).IsAvailable(T0));
        Assert.False(new ClaudePage(() => Usage(1, 1), new Settings { ShowClaude = false }).IsAvailable(T0));
    }

    [Theory]
    [InlineData(0, 0, "5 saat")]
    [InlineData(0, 4, "4s 00dk")]   // the caption takes turns: name, time left
    [InlineData(0, 8, "5 saat")]
    [InlineData(15, 4, "3s 45dk")]
    [InlineData(16, 0, "5 saat")]
    [InlineData(16, 4, "eski")]     // old data says so instead of a wrong time left
    public void Caption_alternates_between_name_and_time_left(int minutes, int shown, string text) =>
        Assert.Equal(text, ClaudePage.Caption("5 saat", Usage(1, 1).Session!, T0, T0.AddMinutes(minutes), TimeSpan.FromSeconds(shown), Texts.Turkish));

    [Fact]
    public void A_reset_window_has_no_time_left_to_show() =>
        Assert.Equal("5 saat", ClaudePage.Caption("5 saat", new(90, T0), T0, T0, TimeSpan.FromSeconds(4), Texts.Turkish));

    [Fact]
    public void Gauge_fills_from_left_to_right()
    {
        int Lit(int percent, int left, int right)
        {
            var f = Render(new ClaudePage(() => Usage(percent, 0), new Settings()));
            return (from x in Enumerable.Range(left, right - left) from y in Enumerable.Range(0, 16) where f.Get(x, y) select x).Count();
        }
        Assert.True(Lit(50, 0, 30) > Lit(0, 0, 30) + 20);
        Assert.Equal(Lit(0, 36, 64), Lit(50, 36, 64)); // right half still empty at 50 %
        Assert.True(Lit(79, 36, 64) > Lit(50, 36, 64) + 20);
    }

    [Fact]
    public void A_window_that_has_reset_shows_no_percent()
    {
        var w = new UsageWindow(90, T0);
        Assert.Equal("--", ClaudePage.Percent(w, T0, Texts.Turkish));
        Assert.Equal("%90", ClaudePage.Percent(w, T0.AddSeconds(-1), Texts.Turkish));
    }

    [Theory]
    [InlineData(0, 2, "2dk")]
    [InlineData(4, 2, "4s 02dk")]
    [InlineData(49, 0, "2g 1s")]
    public void Remaining_time_is_short_turkish(int h, int m, string text) =>
        Assert.Equal(text, ClaudePage.Remaining(new TimeSpan(h, m, 0), Texts.Turkish));

    [Fact]
    public void A_fuller_limit_fills_more_of_the_gauge() =>
        Assert.True(Render(new ClaudePage(() => Usage(70, 70), new Settings())).LitCount >
                    Render(new ClaudePage(() => Usage(10, 10), new Settings())).LitCount + 20);

    [Fact]
    public void A_reset_window_draws_less_than_a_full_one()
    {
        var reset = new UsageSnapshot(new(90, T0.AddHours(-1)), new(90, T0.AddHours(-1)), T0);
        Assert.True(Render(new ClaudePage(() => Usage(90, 90), new Settings())).LitCount >
                    Render(new ClaudePage(() => reset, new Settings())).LitCount);
    }

    [Theory]
    [InlineData("tr")]
    [InlineData("en")]
    public void Every_page_keeps_a_one_pixel_margin_for_the_burn_in_shift(string language)
    {
        var s = new Settings { Language = language };
        IPage[] pages =
        [
            new ClockPage(s),
            new ClaudePage(() => Usage(100, 100), s),
            new VolumePage(() => new VolumeState("d", 100, false), s),
            new VolumePage(() => new VolumeState("d", 0, true), s),
            new BluetoothPage(s) { Name = "Çok uzun adlı bir Bluetooth kulaklık (Örnek)", Connected = true },
            new BluetoothPage(s) { Name = "Hoparlör", Connected = false },
            new MusicPage(() => new Track("Çok uzun bir şarkı adı, ekrana sığmayan", "Bir Sanatçı ve Arkadaşları Orkestrası"), new Settings()),
        ];
        // 23:58 on Wednesday 30 September is about the widest clock page.
        var wide = new DateTimeOffset(2026, 9, 30, 23, 58, 0, TimeSpan.FromHours(3));
        foreach (var p in pages)
            foreach (var at in new[] { T0, wide })
                for (int tick = 0; tick < 40; tick++)
                {
                    var f = new Frame();
                    p.Draw(f, at, TimeSpan.FromMilliseconds(250 * tick));
                    for (int x = 0; x < Frame.Width; x++) Assert.False(f.Get(x, 0) || f.Get(x, 47), $"{p.GetType().Name} x={x}");
                    for (int y = 0; y < Frame.Height; y++) Assert.False(f.Get(0, y) || f.Get(127, y), $"{p.GetType().Name} y={y}");
                }
    }

    [Fact]
    public void Only_a_long_title_scrolls()
    {
        Frame At(string title, int ms)
        {
            var f = new Frame();
            var page = new MusicPage(() => new Track(title, "X"), new Settings());
            page.Draw(new Frame(), T0, TimeSpan.Zero);
            page.Draw(f, T0, TimeSpan.FromMilliseconds(ms));
            return f;
        }
        Assert.Equal(At("Kısa", 0).Pack(), At("Kısa", 5000).Pack());
        var longTitle = new string('W', 40);
        Assert.NotEqual(At("Uzun " + longTitle, 0).Pack(), At("Uzun " + longTitle, 5000).Pack());
    }

    [Fact]
    public void A_new_song_starts_from_the_beginning_of_its_title()
    {
        var track = new Track("A" + new string('W', 40), "X");
        var page = new MusicPage(() => track, new Settings());
        page.Draw(new Frame(), T0, TimeSpan.FromSeconds(60));
        track = new Track("B" + new string('W', 40), "X");
        var changed = new Frame();
        page.Draw(changed, T0, TimeSpan.FromSeconds(61));
        var fresh = new Frame();
        new MusicPage(() => track, new Settings()).Draw(fresh, T0, TimeSpan.Zero);
        Assert.Equal(fresh.Pack(), changed.Pack());
    }

    [Fact]
    public void Louder_draws_a_longer_bar_and_mute_looks_different()
    {
        Frame At(int percent, bool muted) => Render(new VolumePage(() => new VolumeState("d", percent, muted), new Settings()));
        Assert.True(At(90, false).LitCount > At(20, false).LitCount + 200);
        Assert.NotEqual(At(50, false).Pack(), At(50, true).Pack());
    }

    static Frame Render(IPage p)
    {
        var f = new Frame();
        p.Draw(f, T0, TimeSpan.Zero);
        return f;
    }
}
