using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

/// <summary>A line of text that rests, then scrolls past once, over and over. Short text stands still.</summary>
static class Marquee
{
    public const int Left = 2, Right = 126;
    const int Gap = 28;
    const double RestSeconds = 2, PixelsPerSecond = 16;

    public static void Draw(Frame f, PixelText font, int y, string text, TimeSpan shown)
    {
        int w = font.Width(text);
        if (w <= Right - Left)
        {
            font.Draw(f, Left, y, text);
            return;
        }
        int lap = w + Gap;
        double t = shown.TotalSeconds % (RestSeconds + lap / PixelsPerSecond);
        int offset = (int)(Math.Max(0, t - RestSeconds) * PixelsPerSecond);
        font.Draw(f, Left - offset, y, text, Left, Right);
        font.Draw(f, Left - offset + lap, y, text, Left, Right);
    }
}
