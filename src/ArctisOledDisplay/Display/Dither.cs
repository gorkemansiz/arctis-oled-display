namespace ArctisOledDisplay.Display;

/// <summary>Turns shades into the crosshatch pattern of old black-and-white screens.</summary>
public static class Dither
{
    static readonly int[,] Bayer = { { 0, 8, 2, 10 }, { 12, 4, 14, 6 }, { 3, 11, 1, 9 }, { 15, 7, 13, 5 } };

    /// <param name="light">0 = black, 1 = white</param>
    public static bool IsLit(int x, int y, double light) => light > (Bayer[y & 3, x & 3] + 0.5) / 16;
}
