namespace ArctisOledDisplay;

/// <summary>What is known about whether someone is at the computer, and what the hub should do about it.</summary>
public readonly record struct Presence(bool Locked, bool DisplayOff, TimeSpan SinceInput)
{
    /// <summary>Black saves the OLED: always while the monitors sleep, and when locked if there is no animation to play.</summary>
    public bool IsBlack(Settings s) => DisplayOff || (Locked && !s.Screensaver);

    /// <summary>A song stays on screen while someone may be listening, so it only gives way to the lock screen.</summary>
    public bool WantsAnimation(Settings s, bool musicPlaying) =>
        s.Screensaver && (Locked || (SinceInput >= TimeSpan.FromMinutes(s.ScreensaverMinutes) && !musicPlaying));
}
