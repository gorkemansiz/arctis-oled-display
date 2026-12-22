using ArctisOledDisplay.Data;
using ArctisOledDisplay.Display;
using ArctisOledDisplay.Pages;

namespace ArctisOledDisplay.Tests;

public class HubEngineTests
{
    static readonly DateTimeOffset T0 = new(2026, 12, 22, 10, 34, 0, TimeSpan.FromHours(3));

    sealed class FakeDisplay : IDisplay
    {
        public List<Frame> Sent = [];
        public bool Online = true;
        public int Attempts, Releases;
        public Task<bool> SendAsync(Frame f, CancellationToken ct)
        {
            Attempts++;
            if (Online) Sent.Add(f);
            return Task.FromResult(Online);
        }
        public Task ReleaseAsync() { Releases++; return Task.CompletedTask; }
    }

    sealed class DotPage : IPage
    {
        public bool IsAvailable(DateTimeOffset now) => true;
        public void Draw(Frame f, DateTimeOffset now, TimeSpan shown) => f.Set(50, 20);
    }

    readonly FakeDisplay display = new();
    readonly HubEngine engine;
    public HubEngineTests() => engine = new HubEngine(display, new PageDirector([new DotPage()], pages => pages[0]));

    [Fact]
    public async Task Unchanged_picture_is_resent_only_to_keep_the_screen()
    {
        await engine.TickAsync(T0, default);
        await engine.TickAsync(T0.AddSeconds(9), default);
        Assert.Single(display.Sent);
        await engine.TickAsync(T0.AddSeconds(10), default);
        Assert.Equal(2, display.Sent.Count);
    }

    [Fact]
    public async Task Blanked_screen_gets_black_frames_and_keeps_being_held()
    {
        await engine.TickAsync(T0, default);
        engine.Blanked = true;
        await engine.TickAsync(T0.AddSeconds(1), default);
        await engine.TickAsync(T0.AddSeconds(11), default);
        Assert.Equal([1, 0, 0], display.Sent.Select(f => f.LitCount));
        Assert.Equal(0, display.Releases);
    }

    [Fact]
    public async Task Pause_gives_the_screen_back_once_and_resume_draws_again()
    {
        await engine.TickAsync(T0, default);
        engine.Paused = true;
        await engine.TickAsync(T0.AddSeconds(1), default);
        await engine.TickAsync(T0.AddSeconds(2), default);
        Assert.Equal(1, display.Releases);
        engine.Paused = false;
        await engine.TickAsync(T0.AddSeconds(3), default);
        Assert.Equal(2, display.Sent.Count);
    }

    [Fact]
    public async Task Offline_display_is_retried_every_five_seconds()
    {
        display.Online = false;
        await engine.TickAsync(T0, default);
        await engine.TickAsync(T0.AddSeconds(4), default);
        Assert.Equal(1, display.Attempts);
        display.Online = true;
        await engine.TickAsync(T0.AddSeconds(5), default);
        Assert.Single(display.Sent);
    }

    [Fact]
    public async Task Picture_moves_by_at_most_one_pixel_every_two_minutes()
    {
        var spots = new HashSet<(int, int)>();
        (int x, int y)? last = null;
        for (int i = 0; i < 16; i++)
        {
            await engine.TickAsync(T0.AddMinutes(2 * i), default);
            var f = display.Sent[^1];
            var spot = (from x in Enumerable.Range(0, 128) from y in Enumerable.Range(0, 48) where f.Get(x, y) select (x, y)).Single();
            Assert.InRange(spot.x, 49, 51);
            Assert.InRange(spot.y, 19, 21);
            if (last is { } l) Assert.Equal(1, Math.Abs(l.x - spot.x) + Math.Abs(l.y - spot.y));
            last = spot;
            spots.Add(spot);
        }
        Assert.Equal(8, spots.Count);
    }
}
