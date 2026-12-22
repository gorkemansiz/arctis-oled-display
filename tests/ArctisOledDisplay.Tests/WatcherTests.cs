using ArctisOledDisplay.Data;

namespace ArctisOledDisplay.Tests;

public class WatcherTests
{
    static readonly DateTimeOffset T0 = new(2026, 12, 22, 10, 34, 0, TimeSpan.FromHours(3));
    static UsageSnapshot Usage(int session, int week = 10) => new(new(session, T0), new(week, T0), T0);

    [Theory]
    [InlineData(49, 50, true)]
    [InlineData(50, 51, false)]
    [InlineData(70, 85, true)]
    [InlineData(94, 95, true)]
    [InlineData(10, 40, false)]
    [InlineData(90, 0, true)]   // limit was reset after heavy use
    [InlineData(20, 0, false)]  // reset nobody was waiting for
    public void Claude_is_news_at_50_80_95_and_when_a_used_limit_resets(int before, int after, bool news)
    {
        Assert.Equal(news, ClaudeAlert.IsNews(Usage(before), Usage(after)));
        Assert.Equal(news, ClaudeAlert.IsNews(Usage(10, before), Usage(10, after)));
    }

    [Fact]
    public void First_reading_and_missing_data_are_not_news()
    {
        Assert.False(ClaudeAlert.IsNews(null, Usage(90)));
        Assert.False(ClaudeAlert.IsNews(Usage(90), null));
        Assert.False(ClaudeAlert.IsNews(Usage(90), new UsageSnapshot(null, null, T0)));
    }

    [Fact]
    public void Volume_reports_changes_on_the_same_device_only()
    {
        VolumeState? state = new("a", 50, false);
        var w = new VolumeWatcher(() => state);
        Assert.False(w.Refresh()); // starting level
        Assert.False(w.Refresh());
        state = new("a", 52, false);
        Assert.True(w.Refresh());
        Assert.Equal(52, w.Current!.Percent);
        state = new("a", 52, true);
        Assert.True(w.Refresh());
        state = new("b", 90, false);
        Assert.False(w.Refresh()); // another output became the default
        state = null;
        Assert.False(w.Refresh());
        state = new("b", 90, false);
        Assert.False(w.Refresh());
    }
}
