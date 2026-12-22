using ArctisOledDisplay.Display;
using ArctisOledDisplay.Pages;

namespace ArctisOledDisplay.Tests;

public class PageDirectorTests
{
    static readonly DateTimeOffset T0 = new(2026, 12, 22, 10, 34, 0, TimeSpan.FromHours(3));
    static readonly TimeSpan Ten = TimeSpan.FromSeconds(10);

    sealed class StubPage : IPage
    {
        public bool Ready = true;
        public bool IsAvailable(DateTimeOffset now) => Ready;
        public void Draw(Frame f, DateTimeOffset now, TimeSpan shown) { }
    }

    readonly StubPage clock = new(), claude = new(), music = new() { Ready = false }, notice = new();
    readonly PageDirector d;
    public PageDirectorTests() =>
        d = new PageDirector([clock, claude, music], _ => music.Ready ? music : clock);

    [Fact]
    public void Home_page_stays_however_long_it_takes()
    {
        Assert.Same(clock, d.Current(T0));
        Assert.Same(clock, d.Current(T0.AddHours(5)));
        Assert.Equal(TimeSpan.FromHours(5), d.Shown(T0.AddHours(5)));
    }

    [Fact]
    public void Music_takes_over_while_it_plays()
    {
        d.Current(T0);
        music.Ready = true;
        Assert.Same(music, d.Current(T0.AddSeconds(1)));
        Assert.Equal(TimeSpan.Zero, d.Shown(T0.AddSeconds(1)));
        music.Ready = false;
        Assert.Same(clock, d.Current(T0.AddMinutes(4)));
    }

    [Fact]
    public void Notice_shows_for_its_time_then_goes_home()
    {
        d.Notify(notice, Ten, T0);
        Assert.Same(notice, d.Current(T0));
        Assert.Same(notice, d.Current(T0.AddSeconds(9)));
        Assert.Same(clock, d.Current(T0.AddSeconds(10)));
    }

    [Fact]
    public void Repeated_notice_starts_its_time_again()
    {
        d.Notify(notice, Ten, T0);
        d.Notify(notice, Ten, T0.AddSeconds(8));
        Assert.Same(notice, d.Current(T0.AddSeconds(17)));
    }

    [Fact]
    public void Browsing_goes_through_available_pages_both_ways_and_wraps()
    {
        d.Browse(+1, Ten, T0);
        Assert.Same(claude, d.Current(T0));
        d.Browse(+1, Ten, T0); // music has nothing to show
        Assert.Same(clock, d.Current(T0));
        d.Browse(-1, Ten, T0);
        Assert.Same(claude, d.Current(T0));
    }

    [Fact]
    public void Browsed_page_stays_until_the_time_after_the_last_key_is_over()
    {
        d.Browse(+1, Ten, T0);
        Assert.Same(claude, d.Current(T0.AddSeconds(9)));
        Assert.Same(clock, d.Current(T0.AddSeconds(10)));
    }

    [Fact]
    public void Clock_can_be_browsed_to_while_music_plays()
    {
        music.Ready = true;
        d.Browse(+1, Ten, T0);
        Assert.Same(clock, d.Current(T0));
    }

    [Fact]
    public void Notice_interrupts_browsing_and_browsing_dismisses_a_notice()
    {
        d.Browse(+1, TimeSpan.FromSeconds(30), T0);
        d.Notify(notice, Ten, T0.AddSeconds(1));
        Assert.Same(notice, d.Current(T0.AddSeconds(2)));
        Assert.Same(claude, d.Current(T0.AddSeconds(12)));
        d.Notify(notice, Ten, T0.AddSeconds(13));
        d.Browse(-1, Ten, T0.AddSeconds(14));
        Assert.Same(clock, d.Current(T0.AddSeconds(14)));
    }

    [Fact]
    public void Browsed_page_that_loses_its_content_is_left()
    {
        d.Browse(+1, Ten, T0);
        claude.Ready = false;
        Assert.Same(clock, d.Current(T0.AddSeconds(1)));
    }
}
