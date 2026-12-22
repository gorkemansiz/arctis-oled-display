using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using AudioHub.Data;
using AudioHub.Display;
using AudioHub.Pages;
using Microsoft.Win32;

namespace AudioHub;

public sealed class TrayApp : ApplicationContext
{
    const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";

    readonly Settings settings = Settings.Load(Settings.DefaultPath);
    readonly GameSenseDisplay display = new();
    readonly ClaudeUsage usage = new(ClaudeUsage.RunClaudeAsync);
    readonly NowPlaying music = new();
    readonly VolumeWatcher volume = new(VolumeWatcher.ReadDefaultOutput);
    readonly ClaudePage claudePage;
    readonly VolumePage volumePage;
    readonly BluetoothPage bluetoothPage = new();
    readonly PageDirector director;
    readonly HubEngine engine;
    readonly IdleWatcher idle = new();
    readonly ArtPage artPage = new([.. ArtPage.BuiltIn, .. GifScene.LoadFolder(Settings.GifFolder)]);
    readonly BluetoothWatcher bluetooth;
    readonly Hotkeys hotkeys;

    // Filled from other threads, handled by the drawing loop.
    readonly ConcurrentQueue<int> browseSteps = new();
    readonly ConcurrentQueue<(string Name, bool Connected)> bluetoothNews = new();
    volatile bool claudeNews;

    readonly NotifyIcon tray;
    readonly CancellationTokenSource stop = new();
    readonly Task work;

    public TrayApp()
    {
        var clockPage = new ClockPage();
        claudePage = new ClaudePage(() => usage.Snapshot, settings);
        var musicPage = new MusicPage(() => music.Current, settings);
        volumePage = new VolumePage(() => volume.Current);
        director = new PageDirector([clockPage, claudePage, musicPage, artPage], _ =>
        {
            bool playing = musicPage.IsAvailable(DateTimeOffset.Now);
            return idle.Current.WantsAnimation(settings, playing) ? artPage : playing ? musicPage : clockPage;
        });
        engine = new HubEngine(display, director);
        bluetooth = new BluetoothWatcher((name, connected) => bluetoothNews.Enqueue((name, connected)));
        hotkeys = new Hotkeys(browseSteps.Enqueue);
        tray = new NotifyIcon { Icon = DrawIcon(), Text = "AudioHub", ContextMenuStrip = BuildMenu(), Visible = true };
        work = Task.WhenAll(Task.Run(DrawLoopAsync), Task.Run(UsageLoopAsync));
    }

    async Task DrawLoopAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(50));
        for (int tick = 0; await NextAsync(timer); tick++)
        {
            var now = DateTimeOffset.Now;
            engine.Blanked = idle.Current.IsBlack(settings);
            // Pages change four times a second, only the animation needs all twenty.
            bool pageTick = tick % 5 == 0;
            if (!pageTick && !ReferenceEquals(director.Current(now), artPage)) continue;
            if (tick % 20 == 0 && settings.ShowMusic && !engine.Blanked) await music.RefreshAsync();
            if (pageTick) HandleNews(now);
            await engine.TickAsync(now, stop.Token);
        }
    }

    void HandleNews(DateTimeOffset now)
    {
        bool louder = volume.Refresh();
        if (engine.Blanked || engine.Paused)
        {
            bluetoothNews.Clear(); // nobody is looking, old news would only pile up
            browseSteps.Clear();
            return;
        }
        if (claudeNews && !director.IsNotifying(now))
        {
            claudeNews = false;
            if (claudePage.IsAvailable(now)) director.Notify(claudePage, TimeSpan.FromSeconds(settings.AlertSeconds), now);
        }
        if (!director.IsNotifying(now) && bluetoothNews.TryDequeue(out var device))
        {
            (bluetoothPage.Name, bluetoothPage.Connected) = device;
            director.Notify(bluetoothPage, TimeSpan.FromSeconds(6), now);
        }
        if (louder) director.Notify(volumePage, TimeSpan.FromSeconds(2.5), now);
        while (browseSteps.TryDequeue(out int step)) director.Browse(step, TimeSpan.FromSeconds(settings.BrowseSeconds), now);
    }

    async Task UsageLoopAsync()
    {
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        do
        {
            if (settings.ShowClaude && !engine.Paused && !engine.Blanked)
            {
                var before = usage.Snapshot;
                await usage.RefreshIfDueAsync(DateTimeOffset.Now, stop.Token);
                if (ClaudeAlert.IsNews(before, usage.Snapshot)) claudeNews = true;
            }
        } while (await NextAsync(timer));
    }

    async Task<bool> NextAsync(PeriodicTimer timer)
    {
        try { return await timer.WaitForNextTickAsync(stop.Token); }
        catch (OperationCanceledException) { return false; }
    }

    ContextMenuStrip BuildMenu()
    {
        var menu = new ContextMenuStrip();
        var hub = new ToolStripMenuItem { Enabled = false };
        var claude = new ToolStripMenuItem { Enabled = false };
        var keys = new ToolStripMenuItem
        {
            Enabled = false,
            Text = hotkeys.Registered ? "Sayfa gez: Ctrl+Alt+Sol / Sağ" : "Ctrl+Alt+Sol / Sağ başka bir programda",
        };
        var pause = Check("Duraklat", () => engine.Paused, on => engine.Paused = on);
        var showClaude = Check("Claude sayfası", () => settings.ShowClaude, on => { settings.ShowClaude = on; Save(); });
        var showMusic = Check("Şarkı sayfası", () => settings.ShowMusic, on => { settings.ShowMusic = on; Save(); });
        var saver = Check("Ekran koruyucu", () => settings.Screensaver, on => { settings.Screensaver = on; Save(); });
        var autostart = Check("Windows ile başlat", IsAutostart, SetAutostart);
        menu.Items.AddRange([hub, claude, keys, new ToolStripSeparator(), pause, showClaude, showMusic, saver, autostart, new ToolStripSeparator()]);
        menu.Items.Add("GIF klasörünü aç", null, (_, _) => OpenGifFolder());
        menu.Items.Add("Çıkış", null, (_, _) => ExitThread());
        menu.Opening += (_, _) =>
        {
            hub.Text = engine.Paused ? "Hub: duraklatıldı" : engine.Online ? "Hub: bağlı" : "Hub: SteelSeries GG bekleniyor";
            claude.Text = usage.Status switch
            {
                UsageStatus.Ok => $"Claude: güncel ({usage.Snapshot!.FetchedAt:HH:mm})",
                UsageStatus.Waiting => "Claude: bekleniyor",
                UsageStatus.Billed => "Claude: durduruldu, /usage artık ücretsiz değil",
                _ => "Claude: okunamadı, terminalde \"claude auth login\" dene",
            };
        };
        return menu;

        ToolStripMenuItem Check(string text, Func<bool> get, Action<bool> set)
        {
            var item = new ToolStripMenuItem(text);
            item.Click += (_, _) => set(!get());
            menu.Opening += (_, _) => item.Checked = get();
            return item;
        }
    }

    void Save()
    {
        try { settings.Save(Settings.DefaultPath); }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException)
        {
            tray.ShowBalloonTip(5000, "AudioHub", "Ayarlar kaydedilemedi: " + e.Message, ToolTipIcon.Warning);
        }
    }

    void OpenGifFolder()
    {
        try
        {
            Directory.CreateDirectory(Settings.GifFolder);
            Process.Start(new ProcessStartInfo(Settings.GifFolder) { UseShellExecute = true })?.Dispose();
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or System.ComponentModel.Win32Exception)
        {
            tray.ShowBalloonTip(5000, "AudioHub", "Klasör açılamadı: " + e.Message, ToolTipIcon.Warning);
        }
    }

    static string AutostartCommand => $"\"{Environment.ProcessPath}\"";

    static bool IsAutostart()
    {
        using var key = Registry.CurrentUser.OpenSubKey(RunKey);
        return key?.GetValue("AudioHub") as string == AutostartCommand;
    }

    static void SetAutostart(bool on)
    {
        using var key = Registry.CurrentUser.CreateSubKey(RunKey);
        if (on) key.SetValue("AudioHub", AutostartCommand);
        else key.DeleteValue("AudioHub", throwOnMissingValue: false);
    }

    static Icon DrawIcon()
    {
        using var bmp = new Bitmap(16, 16);
        using (var g = Graphics.FromImage(bmp))
        {
            g.Clear(Color.Transparent);
            g.FillRectangle(Brushes.Black, 0, 3, 16, 10);
            g.DrawRectangle(Pens.White, 0, 3, 15, 9);
            g.FillRectangle(Brushes.White, 3, 6, 4, 4);
            g.FillRectangle(Brushes.White, 9, 6, 4, 4);
        }
        IntPtr handle = bmp.GetHicon();
        using var temp = Icon.FromHandle(handle);
        var icon = (Icon)temp.Clone();
        DestroyIcon(handle);
        return icon;
    }

    [DllImport("user32.dll")]
    static extern bool DestroyIcon(IntPtr handle);

    protected override void ExitThreadCore()
    {
        tray.Visible = false;
        idle.Dispose();
        hotkeys.Dispose();
        bluetooth.Dispose();
        stop.Cancel();
        try { work.Wait(TimeSpan.FromSeconds(3)); } catch (AggregateException) { }
        Task.Run(display.ReleaseAsync).Wait(TimeSpan.FromSeconds(3));
        display.Dispose();
        tray.Dispose();
        base.ExitThreadCore();
    }
}
