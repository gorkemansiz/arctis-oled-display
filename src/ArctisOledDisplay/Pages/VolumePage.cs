using ArctisOledDisplay.Data;
using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

public sealed class VolumePage(Func<VolumeState?> volume, Settings settings) : IPage
{
    public bool IsAvailable(DateTimeOffset now) => volume() != null;

    public void Draw(Frame f, DateTimeOffset now, TimeSpan shown)
    {
        if (volume() is not { } v) return;
        DrawSpeaker(f, 3, 5, v.Muted);
        if (v.Muted) PixelText.Bold.Draw(f, 40, 7, settings.Texts.Muted);
        else PixelText.Huge.DrawRight(f, 126, -1, v.Percent.ToString());
        f.Outline(2, 34, 124, 11);
        if (!v.Muted) f.Fill(4, 36, 120 * v.Percent / 100, 7);
    }

    static void DrawSpeaker(Frame f, int x, int y, bool muted)
    {
        f.Fill(x, y + 6, 5, 9);
        for (int i = 0; i < 7; i++) f.Fill(x + 5 + i, y + 6 - i, 1, 9 + 2 * i);
        if (muted)
        {
            for (int i = 0; i < 9; i++)
            {
                f.Fill(x + 16 + i, y + 6 + i, 2, 1);
                f.Fill(x + 16 + i, y + 14 - i, 2, 1);
            }
            return;
        }
        foreach (int r in new[] { 5, 10 }) // sound waves
            for (int dy = -r; dy <= r; dy++)
            {
                int dx = (int)Math.Round(Math.Sqrt(r * r - dy * dy));
                if (Math.Abs(dy) <= dx) f.Fill(x + 11 + dx, y + 10 + dy, 2, 1);
            }
    }
}
