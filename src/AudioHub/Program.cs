using AudioHub.Data;
using AudioHub.Display;
using AudioHub.Pages;

namespace AudioHub;

static class Program
{
    [STAThread]
    static void Main(string[] args)
    {
        if (args is ["--preview", var dir, .. var rest])
        {
            WritePreviews(dir, rest.FirstOrDefault() ?? Settings.GifFolder);
            return;
        }
        using var single = new Mutex(true, @"Local\AudioHub", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApp());
    }

    /// <summary>Writes every page as a PNG with sample data, to judge the look without the hub.</summary>
    static void WritePreviews(string dir, string gifFolder)
    {
        Directory.CreateDirectory(dir);
        var now = new DateTimeOffset(2026, 12, 22, 10, 34, 0, TimeSpan.FromHours(3));
        var s = new Settings();
        UsageSnapshot Usage(int five, int week, double age = 0) =>
            new(new(five, now.AddMinutes(146)), new(week, now.AddHours(47.5)), now.AddMinutes(-age));
        Save("1-clock", new ClockPage(), now);
        Save("2-clock-wide", new ClockPage(), new DateTimeOffset(2026, 9, 30, 20, 48, 0, now.Offset));
        Save("3-claude", new ClaudePage(() => Usage(12, 33), s), now);
        Save("4-claude-old", new ClaudePage(() => Usage(100, 87, 30), s), now);
        Save("5-music", new MusicPage(() => new Track("Gülümse", "Sezen Aksu"), s), now);
        Save("6-music-long", new MusicPage(() => new Track("Şarkı adı ekrana sığmayacak kadar uzun", "東京事変"), s), now, 5);

        Save("7-volume", new VolumePage(() => new VolumeState("", 64, false)), now);
        Save("8-volume-muted", new VolumePage(() => new VolumeState("", 64, true)), now);
        Save("9-bluetooth", new BluetoothPage { Name = "Hoparlör", Connected = true }, now);
        Save("3-claude-left", new ClaudePage(() => Usage(12, 33), s), now, 4);
        int gif = 0;
        foreach (var own in GifScene.LoadFolder(gifFolder))
        {
            for (int i = 0; i < 12; i++) Save($"gif-{gif}-{i:00}", new ArtPage([own]), DateTimeOffset.FromUnixTimeMilliseconds(100 * i + 50));
            gif++;
        }
        for (int scene = 0; scene < ArtPage.BuiltIn.Count; scene++)
            foreach (int second in new[] { 2, 7, 13, 29, 40, 55 })
                Save($"art-{scene}-{second:00}", new ArtPage([ArtPage.BuiltIn[scene]]), DateTimeOffset.FromUnixTimeSeconds(second));

        void Save(string name, IPage page, DateTimeOffset at, double shown = 0)
        {
            var f = new Frame();
            page.Draw(f, at, TimeSpan.FromSeconds(shown));
            using var bmp = f.ToBitmap(5);
            bmp.Save(Path.Combine(dir, name + ".png"));
        }
    }
}
