using System.Globalization;
using AudioHub.Display;

namespace AudioHub.Pages;

public sealed class ClockPage : IPage
{
    static readonly CultureInfo Turkish = CultureInfo.GetCultureInfo("tr-TR");

    public bool IsAvailable(DateTimeOffset now) => true;

    public void Draw(Frame f, DateTimeOffset now, TimeSpan shown)
    {
        // Hours and minutes keep their place around a fixed centre, only the colon blinks.
        const int top = -1, gap = 6;
        PixelText.Huge.DrawRight(f, 64 - gap, top, now.ToString("HH", CultureInfo.InvariantCulture));
        PixelText.Huge.Draw(f, 64 + gap, top, now.ToString("mm", CultureInfo.InvariantCulture));
        if (now.Second % 2 == 0)
        {
            f.Fill(62, 13, 4, 4);
            f.Fill(62, 24, 4, 4);
        }
        PixelText.Small.DrawCentered(f, 33, now.ToString("d MMMM dddd", Turkish));
    }
}
