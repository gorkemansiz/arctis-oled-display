namespace ArctisOledDisplay.Display;

/// <summary>One black-and-white picture for the hub's 128×48 screen.</summary>
public sealed class Frame
{
    public const int Width = 128, Height = 48;
    readonly bool[] px = new bool[Width * Height];

    public int LitCount => px.Count(p => p);

    static bool Inside(int x, int y) => x >= 0 && x < Width && y >= 0 && y < Height;

    public bool Get(int x, int y) => Inside(x, y) && px[y * Width + x];

    public void Set(int x, int y, bool on = true)
    {
        if (Inside(x, y)) px[y * Width + x] = on;
    }

    public void Fill(int x, int y, int w, int h)
    {
        for (int yy = y; yy < y + h; yy++)
            for (int xx = x; xx < x + w; xx++)
                Set(xx, yy);
    }

    public void Outline(int x, int y, int w, int h)
    {
        Fill(x, y, w, 1);
        Fill(x, y + h - 1, w, 1);
        Fill(x, y, 1, h);
        Fill(x + w - 1, y, 1, h);
    }

    public Frame Shifted(int dx, int dy)
    {
        var f = new Frame();
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (px[y * Width + x]) f.Set(x + dx, y + dy);
        return f;
    }

    public bool SameAs(Frame other) => px.AsSpan().SequenceEqual(other.px);

    /// <summary>GameSense layout: row by row from the top left, leftmost pixel in the highest bit.</summary>
    public byte[] Pack()
    {
        var b = new byte[Width * Height / 8];
        for (int i = 0; i < px.Length; i++)
            if (px[i]) b[i / 8] |= (byte)(0x80 >> (i % 8));
        return b;
    }

    public Bitmap ToBitmap(int scale)
    {
        var bmp = new Bitmap(Width * scale, Height * scale);
        using var g = Graphics.FromImage(bmp);
        g.Clear(Color.Black);
        for (int y = 0; y < Height; y++)
            for (int x = 0; x < Width; x++)
                if (Get(x, y)) g.FillRectangle(Brushes.White, x * scale, y * scale, scale - 1, scale - 1);
        return bmp;
    }
}
