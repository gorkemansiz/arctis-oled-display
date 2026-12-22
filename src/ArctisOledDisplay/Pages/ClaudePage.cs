using System.Globalization;
using ArctisOledDisplay.Data;
using ArctisOledDisplay.Display;

namespace ArctisOledDisplay.Pages;

public sealed class ClaudePage(Func<UsageSnapshot?> usage, Settings settings) : IPage
{
    const int UrgentPercent = 80;
    static readonly TimeSpan Fresh = TimeSpan.FromMinutes(15);

    public bool IsAvailable(DateTimeOffset now) => settings.ShowClaude && usage() != null;

    static bool IsUrgent(UsageWindow w, DateTimeOffset now) => w.Percent >= UrgentPercent && !HasReset(w, now);
    static bool HasReset(UsageWindow w, DateTimeOffset now) => w.ResetsAt <= now;

    public void Draw(Frame f, DateTimeOffset now, TimeSpan shown)
    {
        if (usage() is not { } u) return;
        var texts = settings.Texts;
        DrawGauge(f, 32, texts.FiveHours, u.Session, u.FetchedAt, now, shown, texts);
        DrawGauge(f, 95, texts.Week, u.Week, u.FetchedAt, now, shown, texts);
    }

    static void DrawGauge(Frame f, int cx, string name, UsageWindow? w, DateTimeOffset fetchedAt, DateTimeOffset now, TimeSpan shown, Texts texts)
    {
        const int cy = 31;
        bool active = w != null && !HasReset(w, now);
        bool blinkedOff = active && IsUrgent(w!, now) && now.Second % 2 == 1;
        DrawArc(f, cx, cy, active && !blinkedOff ? Math.Min(w!.Percent, 100) / 100.0 : 0);

        string percent = w == null ? "--" : Percent(w, now, texts);
        PixelText.Bold.Draw(f, cx - PixelText.Bold.Width(percent) / 2, cy - 14, percent);
        string caption = w == null ? name : Caption(name, w, fetchedAt, now, shown, texts);
        PixelText.Small.Draw(f, cx - PixelText.Small.Width(caption) / 2, cy + 2, caption);
    }

    /// <summary>A half ring, outlined, filled from the left up to the given share.</summary>
    static void DrawArc(Frame f, int cx, int cy, double share)
    {
        const double outer = 29.5, inner = 24.5;
        bool InRing(int dx, int dy) => dy >= 0 && dx * dx + dy * dy is var d && d <= outer * outer && d >= inner * inner;
        for (int dy = 0; dy < outer; dy++)
            for (int dx = -(int)outer; dx < outer; dx++)
            {
                if (!InRing(dx, dy)) continue;
                bool edge = !InRing(dx - 1, dy) || !InRing(dx + 1, dy) || !InRing(dx, dy - 1) || !InRing(dx, dy + 1);
                bool filled = share > 0 && 1 - Math.Atan2(dy, dx) / Math.PI <= share; // 0 at the left end, 1 at the right
                if (edge || filled) f.Set(cx + dx, cy - dy);
            }
    }

    /// <summary>The line under a gauge takes turns: four seconds the name, four seconds the time left.</summary>
    public static string Caption(string name, UsageWindow w, DateTimeOffset fetchedAt, DateTimeOffset now, TimeSpan shown, Texts texts) =>
        (int)shown.TotalSeconds / 4 % 2 == 0 ? name
        : now - fetchedAt > Fresh ? texts.Stale
        : w.ResetsAt > now ? Remaining(w.ResetsAt.Value - now, texts)
        : name;

    public static string Percent(UsageWindow w, DateTimeOffset now, Texts texts) =>
        HasReset(w, now) ? "--" : string.Format(CultureInfo.InvariantCulture, texts.PercentFormat, w.Percent);

    public static string Remaining(TimeSpan t, Texts texts) =>
        t.TotalDays >= 1 ? $"{(int)t.TotalDays}{texts.DayUnit} {t.Hours}{texts.HourUnit}"
        : t.TotalHours >= 1 ? $"{t.Hours}{texts.HourUnit} {t.Minutes:00}{texts.MinuteUnit}"
        : $"{t.Minutes}{texts.MinuteUnit}";
}
