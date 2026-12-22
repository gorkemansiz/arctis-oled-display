using System.Net;
using System.Text.Json;
using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Tests;

/// Talks to a real local HTTP server that stands in for SteelSeries GG.
public sealed class GameSenseDisplayTests : IDisposable
{
    readonly string props = Path.GetTempFileName();
    readonly List<FakeGg> servers = [];

    sealed class FakeGg : IDisposable
    {
        readonly HttpListener listener = new();
        public readonly List<(string Path, JsonElement Body)> Calls = [];
        public int Status = 200;
        public string Address { get; }
        public FakeGg()
        {
            var probe = new System.Net.Sockets.TcpListener(IPAddress.Loopback, 0);
            probe.Start();
            Address = $"127.0.0.1:{((IPEndPoint)probe.LocalEndpoint).Port}";
            probe.Stop();
            listener.Prefixes.Add($"http://{Address}/");
            listener.Start();
            _ = Task.Run(async () =>
            {
                try
                {
                    while (true)
                    {
                        var c = await listener.GetContextAsync();
                        var body = await JsonDocument.ParseAsync(c.Request.InputStream);
                        lock (Calls) Calls.Add((c.Request.Url!.AbsolutePath, body.RootElement));
                        c.Response.StatusCode = Status;
                        c.Response.Close();
                    }
                }
                catch (Exception) when (!listener.IsListening) { }
            });
        }
        public string[] Paths { get { lock (Calls) return Calls.Select(c => c.Path).ToArray(); } }
        public void Dispose() => listener.Close();
    }

    FakeGg Start()
    {
        var gg = new FakeGg();
        servers.Add(gg);
        File.WriteAllText(props, JsonSerializer.Serialize(new { address = gg.Address }));
        return gg;
    }

    public void Dispose() { servers.ForEach(s => s.Dispose()); File.Delete(props); }

    [Fact]
    public async Task First_frame_registers_then_sends_768_numbers()
    {
        var gg = Start();
        using var d = new GameSenseDisplay(props);
        var f = new Frame();
        f.Set(0, 0);
        Assert.True(await d.SendAsync(f, default));
        Assert.True(await d.SendAsync(f, default));
        Assert.Equal(["/game_metadata", "/bind_game_event", "/game_event", "/game_event"], gg.Paths);

        var bind = gg.Calls[1].Body;
        Assert.True(bind.GetProperty("value_optional").GetBoolean());
        Assert.Equal("screened-128x48", bind.GetProperty("handlers")[0].GetProperty("device-type").GetString());
        var image = gg.Calls[2].Body.GetProperty("data").GetProperty("frame").GetProperty("image-data-128x48");
        Assert.Equal(768, image.GetArrayLength());
        Assert.Equal(128, image[0].GetInt32());
    }

    [Fact]
    public async Task Finds_gg_again_after_it_restarts_on_another_port()
    {
        var first = Start();
        using var d = new GameSenseDisplay(props);
        Assert.True(await d.SendAsync(new Frame(), default));
        first.Dispose();
        Assert.False(await d.SendAsync(new Frame(), default));
        var second = Start();
        Assert.True(await d.SendAsync(new Frame(), default));
        Assert.Equal(["/game_metadata", "/bind_game_event", "/game_event"], second.Paths);
    }

    [Fact]
    public async Task Refused_frame_counts_as_offline()
    {
        Start().Status = 400;
        using var d = new GameSenseDisplay(props);
        Assert.False(await d.SendAsync(new Frame(), default));
    }

    [Fact]
    public async Task Missing_gg_is_offline_not_a_crash()
    {
        using var d = new GameSenseDisplay(props + ".missing");
        Assert.False(await d.SendAsync(new Frame(), default));
        await d.ReleaseAsync();
    }

    [Fact]
    public async Task Release_gives_the_screen_back()
    {
        var gg = Start();
        using var d = new GameSenseDisplay(props);
        await d.SendAsync(new Frame(), default);
        await d.ReleaseAsync();
        Assert.Equal("/stop_game", gg.Paths[^1]);
    }
}
