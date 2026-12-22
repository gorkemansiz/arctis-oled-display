using ArctisOledDisplay.Display;
using ArctisOledDisplay.Pages;

namespace ArctisOledDisplay;

/// <summary>Turns the current page into frames and sends them only when needed.</summary>
public sealed class HubEngine(IDisplay display, PageDirector director)
{
    // GG takes the screen back after 15 s without news.
    static readonly TimeSpan KeepAlive = TimeSpan.FromSeconds(10);
    static readonly TimeSpan RetryAfter = TimeSpan.FromSeconds(5);

    /// <summary>A slow walk around the centre, so no pixel stays lit for hours.</summary>
    static readonly (int X, int Y)[] Walk = [(-1, -1), (0, -1), (1, -1), (1, 0), (1, 1), (0, 1), (-1, 1), (-1, 0)];

    Frame? last;
    DateTimeOffset lastSent, retryAt;
    bool released = true;
    volatile bool blanked, paused;

    public bool Blanked { get => blanked; set => blanked = value; }
    public bool Paused { get => paused; set => paused = value; }
    public bool Online => last != null;

    public async Task TickAsync(DateTimeOffset now, CancellationToken ct)
    {
        if (paused)
        {
            if (!released) await display.ReleaseAsync();
            (released, last) = (true, null);
            return;
        }
        if (now < retryAt) return;

        var frame = blanked ? new Frame() : Render(now);
        if (last != null && frame.SameAs(last) && now - lastSent < KeepAlive) return;

        if (await display.SendAsync(frame, ct)) (last, lastSent, released) = (frame, now, false);
        else (last, retryAt) = (null, now + RetryAfter);
    }

    Frame Render(DateTimeOffset now)
    {
        var frame = new Frame();
        director.Current(now).Draw(frame, now, director.Shown(now));
        var (dx, dy) = Walk[now.ToUnixTimeSeconds() / 120 % Walk.Length];
        return frame.Shifted(dx, dy);
    }
}
