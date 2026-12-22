using ArctisOledDisplay.Data;
using ArctisOledDisplay.Display;
using ArctisOledDisplay.Pages;

namespace ArctisOledDisplay.Tests;

/// <summary>Input from outside (web pages, devices, files) must not be able to break or redirect the app.</summary>
public sealed class HardeningTests : IDisposable
{
    readonly string dir = Directory.CreateTempSubdirectory("arctis-oled-hard-").FullName;
    public void Dispose() => Directory.Delete(dir, true);

    [Fact]
    public void A_web_page_with_a_gigantic_song_title_cannot_stop_the_drawing()
    {
        // Any page can set this text through the browser's media session.
        var page = new MusicPage(() => new Track(new string('W', 2_000_000), new string('\u0645', 2_000_000)), new Settings());
        var f = new Frame();
        page.Draw(f, DateTimeOffset.UnixEpoch, TimeSpan.Zero);
        Assert.True(f.LitCount > 0);
    }

    [Theory]
    [InlineData("203.0.113.7:80")]
    [InlineData("example.com:80")]
    [InlineData("127.0.0.1@example.com:80")]
    [InlineData("127.0.0.1.example.com:80")]
    public void Frames_only_ever_go_to_this_computer(string address) => Assert.False(GameSenseDisplay.IsLocal(address));

    [Theory]
    [InlineData("127.0.0.1:51234")]
    [InlineData("localhost:51234")]
    public void The_local_steelseries_server_is_accepted(string address) => Assert.True(GameSenseDisplay.IsLocal(address));

    [Fact]
    public void Claude_is_never_started_from_a_relative_path_entry()
    {
        File.WriteAllText(Path.Combine(dir, "claude.exe"), "");
        var relative = Path.GetRelativePath(Environment.CurrentDirectory, dir);
        Assert.True(File.Exists(Path.Combine(relative, "claude.exe")));
        Assert.Null(ClaudeUsage.FindClaude([relative, "."]));
        Assert.Equal(Path.Combine(dir, "claude.exe"), ClaudeUsage.FindClaude([relative, $"\"{dir}\""]));
    }

    [Fact]
    public void A_gif_with_absurd_dimensions_is_refused()
    {
        byte[] bomb = [.. "GIF89a"u8, 0xFF, 0xFF, 0xFF, 0xFF, 0x80, 0, 0, 0, 0, 0, 255, 255, 255,
            0x2C, 0, 0, 0, 0, 1, 0, 1, 0, 0, 2, 2, 0x4C, 1, 0, 0x3B];
        File.WriteAllBytes(Path.Combine(dir, "bomb.gif"), bomb);
        Assert.Empty(GifScene.LoadFolder(dir));
    }
}
