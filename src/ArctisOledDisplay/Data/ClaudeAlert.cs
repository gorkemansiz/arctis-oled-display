namespace ArctisOledDisplay.Data;

/// <summary>Decides when Claude usage deserves the screen.</summary>
public static class ClaudeAlert
{
    static readonly int[] Steps = [50, 80, 95];

    public static bool IsNews(UsageSnapshot? before, UsageSnapshot? after) =>
        before != null && after != null && (IsNews(before.Session, after.Session) || IsNews(before.Week, after.Week));

    static bool IsNews(UsageWindow? before, UsageWindow? after)
    {
        if (before == null || after == null) return false;
        bool reachedStep = Steps.Any(s => before.Percent < s && after.Percent >= s);
        bool usedLimitReset = before.Percent >= Steps[0] && after.Percent < before.Percent; // use only falls on a reset
        return reachedStep || usedLimitReset;
    }
}
