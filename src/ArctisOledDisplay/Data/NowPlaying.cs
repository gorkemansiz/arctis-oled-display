using System.Runtime.InteropServices;
using Windows.Media.Control;

namespace ArctisOledDisplay.Data;

public sealed record Track(string Title, string Artist);

/// <summary>The song Windows says is playing, from Spotify, a browser or any other player.</summary>
public sealed class NowPlaying
{
    GlobalSystemMediaTransportControlsSessionManager? manager;

    public Track? Current { get; private set; }

    public async Task RefreshAsync()
    {
        try
        {
            manager ??= await GlobalSystemMediaTransportControlsSessionManager.RequestAsync();
            Current = await ReadAsync(manager);
        }
        catch (Exception e) when (e is COMException or InvalidOperationException or UnauthorizedAccessException)
        {
            (manager, Current) = (null, null); // the player closed while we asked
        }
    }

    static async Task<Track?> ReadAsync(GlobalSystemMediaTransportControlsSessionManager manager)
    {
        var session = manager.GetCurrentSession();
        if (session?.GetPlaybackInfo()?.PlaybackStatus != GlobalSystemMediaTransportControlsSessionPlaybackStatus.Playing) return null;
        var media = await session.TryGetMediaPropertiesAsync();
        return string.IsNullOrWhiteSpace(media?.Title) ? null : new Track(media.Title.Trim(), (media.Artist ?? "").Trim());
    }
}
