using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace ArctisOledDisplay.Display;

/// <summary>
/// Draws text without smoothing, one bit per pixel. Uses Windows fonts, so song titles in any alphabet work.
/// </summary>
public sealed class PixelText(string family, int size, FontStyle style = FontStyle.Regular)
{
    public static readonly PixelText Small = new("Tahoma", 11);
    public static readonly PixelText Bold = new("Tahoma", 13, FontStyle.Bold);
    public static readonly PixelText Huge = new("Bahnschrift", 37, FontStyle.Bold);

    const int MaxLength = 200; // song titles come from web pages and can be any length

    readonly Font font = new(family, size, style, GraphicsUnit.Pixel);
    // The same few texts are drawn several times a second; rendering one takes milliseconds.
    readonly Dictionary<string, Bits> cache = [];

    /// <summary>Lit pixels, cropped on the left and right; rows are kept so baselines line up.</summary>
    readonly record struct Bits(bool[] Px, int W, int H);

    public int Width(string text) => Render(text).W;

    /// <summary>Draws with the first lit column at x. Pixels outside [clipLeft, clipRight) are dropped.</summary>
    public void Draw(Frame f, int x, int y, string text, int clipLeft = 0, int clipRight = Frame.Width)
    {
        var b = Render(text);
        for (int yy = 0; yy < b.H; yy++)
            for (int xx = Math.Max(0, clipLeft - x); xx < b.W && x + xx < clipRight; xx++)
                if (b.Px[yy * b.W + xx]) f.Set(x + xx, y + yy);
    }

    public void DrawCentered(Frame f, int y, string text) => Draw(f, (Frame.Width - Width(text)) / 2, y, text);
    public void DrawRight(Frame f, int right, int y, string text) => Draw(f, right - Width(text), y, text);

    Bits Render(string text)
    {
        if (text.Length > MaxLength) text = text[..MaxLength];
        lock (cache)
        {
            if (cache.TryGetValue(text, out var known)) return known;
            using var format = new StringFormat(StringFormat.GenericTypographic)
            {
                FormatFlags = StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces,
            };
            using var probe = new Bitmap(1, 1);
            using var pg = Graphics.FromImage(probe);
            pg.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
            int w = (int)Math.Ceiling(pg.MeasureString(text, font, int.MaxValue, format).Width) + 2 * size;
            int h = size * 3 / 2;

            using var bmp = new Bitmap(w, h, PixelFormat.Format32bppArgb);
            using (var g = Graphics.FromImage(bmp))
            {
                g.Clear(Color.Black);
                g.TextRenderingHint = TextRenderingHint.SingleBitPerPixelGridFit;
                g.DrawString(text, font, Brushes.White, size, 0, format);
            }
            var data = bmp.LockBits(new Rectangle(0, 0, w, h), ImageLockMode.ReadOnly, PixelFormat.Format32bppArgb);
            var raw = new int[w * h];
            Marshal.Copy(data.Scan0, raw, 0, raw.Length);
            bmp.UnlockBits(data);

            int left = w, right = -1;
            for (int i = 0; i < raw.Length; i++)
                if ((raw[i] & 0xFF) > 127) { left = Math.Min(left, i % w); right = Math.Max(right, i % w); }
            int cw = Math.Max(0, right - left + 1);
            var px = new bool[cw * h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < cw; x++)
                    px[y * cw + x] = (raw[y * w + left + x] & 0xFF) > 127;
            if (cache.Count >= 64) cache.Clear();
            return cache[text] = new Bits(px, cw, h);
        }
    }
}
