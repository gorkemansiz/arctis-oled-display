using System.Net.Http.Json;
using System.Text.Json;

namespace ArctisOledDisplay.Display;

/// <summary>Draws on the hub through SteelSeries GG's local GameSense server.</summary>
public sealed class GameSenseDisplay(string corePropsPath = GameSenseDisplay.DefaultCoreProps) : IDisplay, IDisposable
{
    const string DefaultCoreProps = @"C:\ProgramData\SteelSeries\SteelSeries Engine 3\coreProps.json";
    const string Game = "ARCTIS_OLED_DISPLAY", Event = "SCREEN";

    readonly HttpClient http = new(new SocketsHttpHandler { UseProxy = false, AllowAutoRedirect = false }) { Timeout = TimeSpan.FromSeconds(3) };
    string? address; // null until registered with the running GG
    int counter;

    public async Task<bool> SendAsync(Frame frame, CancellationToken ct)
    {
        try
        {
            if (address == null) await RegisterAsync(ct);
            counter = (counter + 1) % 100;
            await PostAsync("game_event", new Dictionary<string, object>
            {
                ["game"] = Game,
                ["event"] = Event,
                ["data"] = new Dictionary<string, object>
                {
                    ["value"] = counter,
                    ["frame"] = new Dictionary<string, object> { ["image-data-128x48"] = Numbers(frame) },
                },
            }, ct);
            return true;
        }
        catch (Exception e) when (IsOffline(e) && !ct.IsCancellationRequested)
        {
            address = null; // GG may come back on another port and without our registration
            return false;
        }
    }

    public async Task ReleaseAsync()
    {
        if (address == null) return;
        try { await PostAsync("stop_game", new { game = Game }, default); }
        catch (Exception e) when (IsOffline(e)) { address = null; }
    }

    async Task RegisterAsync(CancellationToken ct)
    {
        using (var props = JsonDocument.Parse(await File.ReadAllTextAsync(corePropsPath, ct)))
        {
            var found = props.RootElement.GetProperty("address").GetString();
            if (!IsLocal(found)) throw new InvalidOperationException("The GameSense address is not on this computer.");
            address = found;
        }
        await PostAsync("game_metadata", new { game = Game, game_display_name = "Arctis OLED Display", developer = "gorkemansiz" }, ct);
        await PostAsync("bind_game_event", new Dictionary<string, object>
        {
            ["game"] = Game,
            ["event"] = Event,
            ["value_optional"] = true,
            ["handlers"] = new[]
            {
                new Dictionary<string, object>
                {
                    ["device-type"] = "screened-128x48",
                    ["zone"] = "one",
                    ["mode"] = "screen",
                    ["datas"] = new[]
                    {
                        new Dictionary<string, object> { ["has-text"] = false, ["image-data"] = Numbers(new Frame()) },
                    },
                },
            },
        }, ct);
    }

    /// <summary>Frames hold song titles and device names; a changed address file must not send them elsewhere.</summary>
    public static bool IsLocal(string? address) =>
        Uri.TryCreate($"http://{address}/", UriKind.Absolute, out var uri) && uri.IsLoopback && uri.UserInfo == "";

    // byte[] would be written as a base64 string, GameSense wants a list of numbers.
    static int[] Numbers(Frame f) => Array.ConvertAll(f.Pack(), b => (int)b);

    async Task PostAsync(string path, object body, CancellationToken ct)
    {
        using var reply = await http.PostAsJsonAsync($"http://{address}/{path}", body, ct);
        reply.EnsureSuccessStatusCode();
    }

    static bool IsOffline(Exception e) =>
        e is HttpRequestException or OperationCanceledException or IOException or UnauthorizedAccessException
            or JsonException or KeyNotFoundException or InvalidOperationException or UriFormatException;

    public void Dispose() => http.Dispose();
}
