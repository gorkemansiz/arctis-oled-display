using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

/// <summary>A decorative animation. Time runs from 0 to 60 seconds, then the next scene takes over.</summary>
public interface IScene
{
    void Draw(Frame f, double t);
}

/// <summary>The screensaver: every scene plays for a minute, in turn.</summary>
public sealed class ArtPage(IReadOnlyList<IScene> scenes) : IPage
{
    public static IReadOnlyList<IScene> BuiltIn { get; } = [new EyesScene()];

    public bool IsAvailable(DateTimeOffset now) => scenes.Count > 0;

    public void Draw(Frame f, DateTimeOffset now, TimeSpan shown)
    {
        double seconds = now.ToUnixTimeMilliseconds() / 1000.0;
        scenes[(int)((long)(seconds / 60) % scenes.Count)].Draw(f, seconds % 60);
    }
}
