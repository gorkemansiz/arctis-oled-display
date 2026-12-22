using ArctisOledDisplay.Display;
using ArctisOledDisplay.Pages;

namespace ArctisOledDisplay.Tests;

public sealed class PixelAnimationTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("arctis-oled-gif-").FullName;
    public void Dispose() => Directory.Delete(dir, true);

    /// <summary>A 1×1 GIF with a black and a white frame, 200 ms each.</summary>
    static readonly byte[] BlackThenWhite =
    [
        .. "GIF89a"u8, 1, 0, 1, 0, 0x80, 0, 0, 0, 0, 0, 255, 255, 255,
        0x21, 0xF9, 4, 0, 20, 0, 0, 0, 0x2C, 0, 0, 0, 0, 1, 0, 1, 0, 0, 2, 2, 0x44, 1, 0,
        0x21, 0xF9, 4, 0, 20, 0, 0, 0, 0x2C, 0, 0, 0, 0, 1, 0, 1, 0, 0, 2, 2, 0x4C, 1, 0,
        0x3B,
    ];

    static Frame At(IScene scene, double t) { var f = new Frame(); scene.Draw(f, t); return f; }

    [Fact]
    public void Gif_fills_the_screen_and_loops_at_its_own_speed()
    {
        File.WriteAllBytes(Path.Combine(dir, "a.gif"), BlackThenWhite);
        var gif = Assert.Single(GifScene.LoadFolder(dir));
        Assert.Equal([0, 128 * 48, 0, 128 * 48], new[] { 0.1, 0.3, 0.5, 0.7 }.Select(t => At(gif, t).LitCount));
    }

    [Fact]
    public void Broken_gifs_and_a_missing_folder_are_skipped()
    {
        File.WriteAllText(Path.Combine(dir, "bad.gif"), "not a gif");
        Assert.Empty(GifScene.LoadFolder(dir));
        Assert.Empty(GifScene.LoadFolder(Path.Combine(dir, "missing")));
    }

    public static TheoryData<IScene> Scenes => [.. ArtPage.BuiltIn];

    [Theory, MemberData(nameof(Scenes))]
    public void Scene_moves_is_hardly_ever_empty_and_spares_the_screen(IScene scene)
    {
        var frames = Enumerable.Range(0, 240).Select(i => At(scene, i * 0.25)).ToList();
        Assert.All(frames, f => Assert.InRange(f.LitCount, 0, 128 * 48 * 45 / 100));
        int dark = frames.Count(f => f.LitCount < 20); // the eyes may all be closed for a moment between two rounds
        Assert.True(dark <= 8, $"dark for {dark * 0.25} s");
        Assert.True(frames.Zip(frames.Skip(4)).Count(p => !p.First.SameAs(p.Second)) > 200);
        // no pixel stays lit for the whole minute
        for (int y = 0; y < Frame.Height; y++)
            for (int x = 0; x < Frame.Width; x++)
                Assert.False(frames.All(f => f.Get(x, y)), $"{x},{y}");
    }

    [Theory, MemberData(nameof(Scenes))]
    public void Scene_never_jumps_from_one_frame_to_the_next(IScene scene)
    {
        Frame before = At(scene, 0);
        for (int i = 1; i < 1200; i++)
        {
            var now = At(scene, i * 0.05);
            byte[] a = before.Pack(), b = now.Pack();
            int changed = a.Zip(b).Sum(p => System.Numerics.BitOperations.PopCount((uint)(p.First ^ p.Second)));
            Assert.True(changed < 330, $"{scene.GetType().Name} changes {changed} pixels at {i * 0.05:0.00} s");
            before = now;
        }
    }

    [Fact]
    public void Every_scene_gets_its_minute()
    {
        var seen = new List<string>();
        var page = new ArtPage([new Probe(seen, "a"), new Probe(seen, "b")]);
        var t0 = DateTimeOffset.FromUnixTimeSeconds(1200);
        foreach (int s in new[] { 0, 59, 60, 119, 120 }) page.Draw(new Frame(), t0.AddSeconds(s), TimeSpan.Zero);
        Assert.Equal(["a0", "a59", "b0", "b59", "a0"], seen);
    }

    sealed class Probe(List<string> seen, string name) : IScene
    {
        public void Draw(Frame f, double t) => seen.Add($"{name}{t:0}");
    }
}
