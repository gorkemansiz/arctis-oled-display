using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

static class Noise
{
    /// <summary>0 before the start, 1 after the end, easing in and out between.</summary>
    public static double Ease(double x) => Math.Clamp(x, 0, 1) is var c ? c * c * (3 - 2 * c) : 0;

    /// <summary>The same number between 0 and 1 for the same input, every time.</summary>
    public static double At(int a, int b = 0)
    {
        uint h = (uint)(a * 374761393 + b * 668265263);
        h = (h ^ (h >> 13)) * 1274126177;
        return ((h ^ (h >> 16)) & 0xFFFF) / 65536.0;
    }
}

/// <summary>Eyes in the dark that open one by one, look around together and blink.</summary>
public sealed class EyesScene : IScene
{
    const double Half = 30; // they all close and open again somewhere else, so no pixel stays lit

    static readonly (int X, int Y, int W, int H)[] Eyes =
    [
        (64, 23, 21, 12),
        (13, 9, 10, 6), (36, 8, 8, 5), (92, 8, 9, 5), (115, 11, 10, 6),
        (10, 27, 8, 5), (31, 23, 9, 6), (100, 25, 11, 7), (120, 29, 6, 4),
        (16, 40, 11, 6), (37, 39, 9, 5), (56, 42, 8, 4), (86, 40, 9, 6), (111, 41, 9, 5),
    ];

    public void Draw(Frame f, double t)
    {
        bool mirrored = t >= Half;
        double local = t % Half;
        // Everyone follows the same thing: a glide to the next spot, then a rest.
        int look = (int)(local / 2.4);
        double glide = Noise.Ease(local % 2.4 / 0.9);
        double Gaze(int axis) => (Noise.At(look, axis) * (1 - glide) + Noise.At(look + 1, axis) * glide) * 2 - 1;
        double gazeX = Gaze(7), gazeY = Gaze(8);
        for (int i = 0; i < Eyes.Length; i++)
        {
            var (x, y, w, h) = Eyes[i];
            DrawEye(f, mirrored ? Frame.Width - 1 - x : x, y, w, h, Openness(i, local), gazeX, gazeY);
        }
    }

    static double Openness(int i, double t)
    {
        double opens = i == 0 ? 0.3 : 0.3 + 3.5 * Noise.At(i, 1), closes = Half - 1.6 + Noise.At(i, 2);
        double open = Math.Min((t - opens) / 0.5, (closes - t) / 0.4);
        double period = 4 + 4 * Noise.At(i, 3), phase = (t + period * Noise.At(i, 4)) % period;
        return Noise.Ease(Math.Min(open, Math.Abs(phase - 0.4) / 0.35));
    }

    static void DrawEye(Frame f, int cx, int cy, int w, int h, double open, double gazeX, double gazeY)
    {
        bool big = h > 8; // only a big eye has room for a patterned iris
        double iris = h * (big ? 0.72 : 0.6), pupil = big ? iris * 0.5 : iris;
        double ix = cx + gazeX * w * 0.28, iy = cy + gazeY * h * 0.18;
        for (int dx = -w; dx <= w; dx++)
        {
            double lid = h * Math.Pow(1 - (double)dx * dx / (w * w), 0.8) * open;
            if (lid < 0.7) // closed: only the lash line, dotted at its ends
            {
                if (open > -0.01 && Math.Abs(dx) < w * 0.7) f.Set(cx + dx, cy + (int)Math.Round(h * 0.25 * (1 - (double)dx * dx / (w * w))));
                continue;
            }
            for (int dy = -h; dy <= h; dy++)
            {
                if (Math.Abs(dy) > lid) continue;
                int x = cx + dx, y = cy + dy;
                double d = Math.Sqrt((x - ix) * (x - ix) + (y - iy) * (y - iy));
                bool glint = Math.Abs(x - ix + iris * 0.35) < Math.Max(0.5, h / 9.0) && Math.Abs(y - iy + iris * 0.35) < Math.Max(0.5, h / 9.0);
                double light = glint ? 1 : d < pupil ? 0 : d < iris - 1 ? 0.35 : d < iris ? 0 : 1;
                if (Math.Abs(dx) > w * 0.75) light = Math.Min(light, 0.6); // shaded corners
                if (Dither.IsLit(x, y, light)) f.Set(x, y);
            }
        }
    }
}
