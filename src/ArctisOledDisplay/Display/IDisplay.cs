namespace ArctisOledDisplay.Display;

public interface IDisplay
{
    /// <summary>Shows a frame. False when the screen could not be reached.</summary>
    Task<bool> SendAsync(Frame frame, CancellationToken ct);

    /// <summary>Gives the screen back to the hub's own menu.</summary>
    Task ReleaseAsync();
}
