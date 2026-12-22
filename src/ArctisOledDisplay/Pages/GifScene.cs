using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

/// <summary>A GIF of the user's own, cropped to fill the screen and turned into black and white.</summary>
public sealed class GifScene : IScene
{
    const int FrameDelay = 0x5100, MaxSide = 4096, MaxFrames = 500;
    const long MaxBytes = 20_000_000;
    readonly List<(Frame Picture, double Until)> frames = [];

    public static IReadOnlyList<IScene> LoadFolder(string dir)
    {
        var scenes = new List<IScene>();
        if (!Directory.Exists(dir)) return scenes;
        foreach (var path in Directory.GetFiles(dir, "*.gif").Order())
            try { scenes.Add(new GifScene(path)); }
            // GDI+ reports a file it cannot read as any of these.
            catch (Exception e) when (e is IOException or UnauthorizedAccessException or ArgumentException or ExternalException or OutOfMemoryException) { }
        return scenes;
    }

    GifScene(string path)
    {
        using var stream = File.OpenRead(path);
        if (stream.Length > MaxBytes) throw new ArgumentException("GIF file too large");
        using var image = Image.FromStream(stream);
        if (Math.Max(image.Width, image.Height) > MaxSide) throw new ArgumentException("GIF picture too large");
        var delays = image.PropertyIdList.Contains(FrameDelay) ? image.GetPropertyItem(FrameDelay)?.Value : null;
        double until = 0;
        for (int i = 0, count = Math.Min(MaxFrames, image.GetFrameCount(FrameDimension.Time)); i < count; i++)
        {
            image.SelectActiveFrame(FrameDimension.Time, i);
            int hundredths = delays?.Length >= i * 4 + 4 ? BitConverter.ToInt32(delays, i * 4) : 0;
            until += hundredths <= 1 ? 0.1 : hundredths / 100.0; // browsers treat "no delay" the same way
            frames.Add((Convert(image), until));
        }
    }

    public void Draw(Frame f, double t)
    {
        double at = t % frames[^1].Until;
        var picture = frames.First(x => at < x.Until).Picture;
        for (int y = 0; y < Frame.Height; y++)
            for (int x = 0; x < Frame.Width; x++)
                if (picture.Get(x, y)) f.Set(x, y);
    }

    static Frame Convert(Image source)
    {
        using var bmp = new Bitmap(Frame.Width, Frame.Height, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(bmp))
        using (var edges = new ImageAttributes())
        {
            g.Clear(Color.Black);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            edges.SetWrapMode(WrapMode.TileFlipXY); // no dark rim from blending with the outside
            double scale = Math.Max((double)Frame.Width / source.Width, (double)Frame.Height / source.Height);
            int w = (int)Math.Ceiling(source.Width * scale), h = (int)Math.Ceiling(source.Height * scale);
            g.DrawImage(source, new Rectangle((Frame.Width - w) / 2, (Frame.Height - h) / 2, w, h),
                0, 0, source.Width, source.Height, GraphicsUnit.Pixel, edges);
        }
        var frame = new Frame();
        for (int y = 0; y < Frame.Height; y++)
            for (int x = 0; x < Frame.Width; x++)
                if (Dither.IsLit(x, y, (bmp.GetPixel(x, y).GetBrightness() - 0.5) * 2 + 0.5)) frame.Set(x, y);
        return frame;
    }
}
