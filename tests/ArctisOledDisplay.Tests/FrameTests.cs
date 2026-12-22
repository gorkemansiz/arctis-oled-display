using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Tests;

public class FrameTests
{
    [Theory]
    [InlineData(0, 0, 0, 0x80)]
    [InlineData(127, 0, 15, 0x01)]
    [InlineData(0, 47, 752, 0x80)]
    [InlineData(127, 47, 767, 0x01)]
    public void Pack_puts_each_corner_in_its_bit(int x, int y, int index, int value)
    {
        var f = new Frame();
        f.Set(x, y);
        var packed = f.Pack();
        Assert.Equal(768, packed.Length);
        Assert.Equal(value, packed[index]);
        Assert.Equal(1, packed.Count(b => b != 0));
    }

    [Fact]
    public void Drawing_outside_the_screen_is_ignored()
    {
        var f = new Frame();
        f.Set(-1, 0); f.Set(128, 0); f.Set(0, -1); f.Set(0, 48);
        Assert.All(f.Pack(), b => Assert.Equal(0, b));
    }

    [Fact]
    public void Shifted_moves_pixels_without_wrapping()
    {
        var f = new Frame();
        f.Set(10, 10); f.Set(127, 5);
        var s = f.Shifted(1, -1);
        Assert.True(s.Get(11, 9));
        Assert.Equal(1, s.LitCount);
    }

    [Theory]
    [InlineData("g", "ğ")]
    [InlineData("s", "ş")]
    [InlineData("c", "ç")]
    [InlineData("i", "ı")]
    [InlineData("I", "İ")]
    [InlineData("o", "ö")]
    [InlineData("u", "ü")]
    public void Turkish_letters_look_different_from_their_plain_twin(string plain, string turkish)
    {
        Assert.NotEqual(Draw(plain).Pack(), Draw(turkish).Pack());
    }

    [Fact]
    public void Text_width_matches_what_is_drawn()
    {
        var f = Draw("Çarşamba");
        int right = Enumerable.Range(0, Frame.Width).Last(x => Enumerable.Range(0, Frame.Height).Any(y => f.Get(x, y)));
        Assert.InRange(PixelText.Small.Width("Çarşamba"), right, right + 3);
    }

    static Frame Draw(string s)
    {
        var f = new Frame();
        PixelText.Small.Draw(f, 0, 10, s);
        Assert.True(f.LitCount > 0);
        return f;
    }
}
