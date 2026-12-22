namespace ArctisOledDisplay.Pages;

/// <summary>
/// Decides what is on screen: a short notice first, then the page picked with the keyboard, else the home page.
/// </summary>
public sealed class PageDirector(IReadOnlyList<IPage> pages, Func<IReadOnlyList<IPage>, IPage> home)
{
    IPage? notice, browsed, current;
    DateTimeOffset noticeUntil, browsedUntil, since;

    public IPage Current(DateTimeOffset now)
    {
        var page = notice != null && now < noticeUntil ? notice : Resting(now);
        if (!ReferenceEquals(page, current)) (current, since) = (page, now);
        return page;
    }

    public TimeSpan Shown(DateTimeOffset now) => now - since;

    public bool IsNotifying(DateTimeOffset now) => notice != null && now < noticeUntil;

    public void Notify(IPage page, TimeSpan duration, DateTimeOffset now) => (notice, noticeUntil) = (page, now + duration);

    /// <summary>Moves to the next (+1) or previous (-1) page that has something to show.</summary>
    public void Browse(int step, TimeSpan stay, DateTimeOffset now)
    {
        int index = pages.ToList().IndexOf(Resting(now));
        do index = (index + step + pages.Count) % pages.Count;
        while (!pages[index].IsAvailable(now));
        (browsed, browsedUntil, notice) = (pages[index], now + stay, null);
    }

    IPage Resting(DateTimeOffset now) =>
        browsed != null && now < browsedUntil && browsed.IsAvailable(now) ? browsed : home(pages);
}
