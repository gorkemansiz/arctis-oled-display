using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

/// <summary>One picture for the hub. Pages leave a 1 px margin, the burn-in shift moves into it.</summary>
public interface IPage
{
    bool IsAvailable(DateTimeOffset now);
    void Draw(Frame f, DateTimeOffset now, TimeSpan shown);
}
