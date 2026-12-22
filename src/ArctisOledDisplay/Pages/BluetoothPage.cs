using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

public sealed class BluetoothPage(Settings settings) : IPage
{
    public string Name { get; set; } = "";
    public bool Connected { get; set; }

    public bool IsAvailable(DateTimeOffset now) => true;

    public void Draw(Frame f, DateTimeOffset now, TimeSpan shown)
    {
        DrawRune(f, 6, 3);
        PixelText.Small.Draw(f, 30, 1, "Bluetooth");
        PixelText.Bold.Draw(f, 30, 14, Connected ? settings.Texts.Connected : settings.Texts.Disconnected);
        Marquee.Draw(f, PixelText.Small, 33, Name, shown);
    }

    static void DrawRune(Frame f, int x, int y)
    {
        // A vertical stem with the two arrow heads, 12 wide and 25 high.
        f.Fill(x + 5, y, 2, 25);
        for (int i = 0; i <= 6; i++)
        {
            f.Fill(x + 5 + i, y + i, 2, 1);          // top, going out
            f.Fill(x + 11 - i, y + 6 + i, 2, 1);     // and back to the middle
            f.Fill(x + 5 + i, y + 12 + i, 2, 1);     // bottom, going out
            f.Fill(x + 11 - i, y + 18 + i, 2, 1);    // and back to the stem
        }
        for (int i = 0; i <= 5; i++)
        {
            f.Fill(x + i, y + 7 + i, 2, 1);          // left strokes
            f.Fill(x + i, y + 17 - i, 2, 1);
        }
    }
}
