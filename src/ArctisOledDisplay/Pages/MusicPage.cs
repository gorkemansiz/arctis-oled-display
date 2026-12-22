using System.Globalization;
using ArctisOledDisplay.Data;
using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

public sealed class MusicPage(Func<Track?> track, Settings settings) : IPage
{
    Track? drawn;
    TimeSpan started;

    public bool IsAvailable(DateTimeOffset now) => settings.ShowMusic && track() != null;

    public void Draw(Frame f, DateTimeOffset now, TimeSpan shown)
    {
        if (track() is not { } t) return;
        if (t != drawn || shown < started) (drawn, started) = (t, shown); // new song, or the page came back
        Marquee.Draw(f, PixelText.Bold, 1, t.Title, shown - started);
        Marquee.Draw(f, PixelText.Small, 17, t.Artist, shown - started);
        DrawNote(f, Marquee.Left, 34);
        PixelText.Small.DrawRight(f, Marquee.Right, 33, now.ToString("HH:mm", CultureInfo.InvariantCulture));
    }

    static void DrawNote(Frame f, int x, int y)
    {
        f.Fill(x + 3, y, 7, 2);
        f.Fill(x + 3, y, 1, 9);
        f.Fill(x + 9, y, 1, 8);
        f.Fill(x, y + 8, 4, 3);
        f.Fill(x + 6, y + 7, 4, 3);
    }
}
