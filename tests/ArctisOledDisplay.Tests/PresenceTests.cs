namespace ArctisOledDisplay.Tests;

public class PresenceTests
{
    [Theory]
    // locked, monitors off, minutes untouched, music, screensaver on => black, animation
    [InlineData(false, false, 0, false, true, false, false)]
    [InlineData(false, false, 4, false, true, false, false)]
    [InlineData(false, false, 5, false, true, false, true)]
    [InlineData(false, false, 60, true, true, false, false)]  // the song stays on screen
    [InlineData(true, false, 0, true, true, false, true)]
    [InlineData(true, true, 60, false, true, true, true)]     // monitors asleep: always black
    [InlineData(true, false, 0, false, false, true, false)]   // screensaver off: black when locked
    [InlineData(false, false, 60, false, false, false, false)]
    public void Decides_between_pages_animation_and_black(
        bool locked, bool off, int minutes, bool music, bool saver, bool black, bool animation)
    {
        var p = new Presence(locked, off, TimeSpan.FromMinutes(minutes));
        var s = new Settings { Screensaver = saver };
        Assert.Equal(black, p.IsBlack(s));
        Assert.Equal(animation, p.WantsAnimation(s, music));
    }
}
