using System.Diagnostics;
using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ArctisOledDisplay.Data;

public sealed record UsageWindow(int Percent, DateTimeOffset? ResetsAt);
public sealed record UsageSnapshot(UsageWindow? Session, UsageWindow? Week, DateTimeOffset FetchedAt);
public enum UsageStatus { Waiting, Ok, Failed, Billed }

/// <summary>
/// Plan limits, read with <c>claude -p /usage</c>. That is a local command: no model call, no cost.
/// Should a future Claude Code treat it as a prompt, it would spend the user's limit, so polling then stops.
/// </summary>
public sealed partial class ClaudeUsage(Func<CancellationToken, Task<string>> run)
{
    static readonly TimeSpan Every = TimeSpan.FromMinutes(5);
    DateTimeOffset? lastAttempt;

    public UsageSnapshot? Snapshot { get; private set; }
    public UsageStatus Status { get; private set; } = UsageStatus.Waiting;

    public async Task RefreshIfDueAsync(DateTimeOffset now, CancellationToken ct)
    {
        if (Status == UsageStatus.Billed || now - lastAttempt < Every) return;
        lastAttempt = now;
        try
        {
            var (status, snapshot) = Parse(await run(ct), now);
            Status = status;
            Snapshot = snapshot ?? Snapshot;
        }
        catch (Exception) when (!ct.IsCancellationRequested)
        {
            Status = UsageStatus.Failed; // claude missing, signed out or stuck: keep the last answer, it ages visibly
        }
    }

    public static (UsageStatus Status, UsageSnapshot? Snapshot) Parse(string stdout, DateTimeOffset now)
    {
        string text;
        try
        {
            using var doc = JsonDocument.Parse(stdout);
            var root = doc.RootElement;
            if (root.ValueKind != JsonValueKind.Object) return (UsageStatus.Failed, null);
            if (Number(root, "total_cost_usd") > 0 || Number(root, "duration_api_ms") > 0) return (UsageStatus.Billed, null);
            text = root.TryGetProperty("result", out var r) ? r.GetString() ?? "" : "";
        }
        catch (Exception e) when (e is JsonException or InvalidOperationException) { return (UsageStatus.Failed, null); }

        UsageWindow? session = null, week = null;
        foreach (Match m in LimitLine().Matches(text))
        {
            var window = new UsageWindow(int.Parse(m.Groups["pct"].Value, CultureInfo.InvariantCulture), ResetTime(m, now));
            if (m.Groups["name"].Value == "session") session = window; else week = window;
        }
        return session == null && week == null
            ? (UsageStatus.Failed, null)
            : (UsageStatus.Ok, new UsageSnapshot(session, week, now));
    }

    static double Number(JsonElement o, string name) =>
        o.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetDouble() : 0;

    [GeneratedRegex(@"^\s*Current (?<name>session|week \(all models\)): (?<pct>\d{1,3})% used(?:.*?resets (?:(?<mon>[A-Z][a-z]{2}) (?<day>\d{1,2})(?:,| at) )?(?<h>\d{1,2})(?::(?<m>\d{2}))?(?<ap>am|pm)(?: \((?<tz>[^)]+)\))?)?", RegexOptions.Multiline)]
    private static partial Regex LimitLine();

    static DateTimeOffset? ResetTime(Match m, DateTimeOffset now)
    {
        if (!m.Groups["h"].Success) return null;
        var zone = m.Groups["tz"].Success && TimeZoneInfo.TryFindSystemTimeZoneById(m.Groups["tz"].Value, out var z) ? z : TimeZoneInfo.Local;
        var local = TimeZoneInfo.ConvertTime(now, zone).DateTime;
        int hour = int.Parse(m.Groups["h"].Value) % 12 + (m.Groups["ap"].Value == "pm" ? 12 : 0);
        var time = new TimeSpan(hour, m.Groups["m"].Success ? int.Parse(m.Groups["m"].Value) : 0, 0);

        DateTime at;
        if (m.Groups["mon"].Success)
        {
            if (!DateTime.TryParseExact($"{m.Groups["mon"].Value} {m.Groups["day"].Value} {local.Year}", "MMM d yyyy",
                    CultureInfo.InvariantCulture, DateTimeStyles.None, out var date)) return null;
            at = date + time;
            if (at < local.AddMonths(-6)) at = at.AddYears(1); // "Jan 2" read in December
        }
        else
        {
            at = local.Date + time;
            if (at <= local) at = at.AddDays(1);
        }
        return new DateTimeOffset(at, zone.GetUtcOffset(at));
    }

    /// <summary>Runs the real command. Arguments go straight to claude.exe, no shell can rewrite "/usage".</summary>
    public static async Task<string> RunClaudeAsync(CancellationToken ct)
    {
        var info = new ProcessStartInfo(FindClaude(SearchPath()) ?? throw new FileNotFoundException("claude.exe not found"))
        {
            ArgumentList = { "-p", "/usage", "--no-session-persistence", "--output-format", "json", "--max-turns", "1" },
            // Claude Code obeys settings files in its working folder, so not a shared one like %TEMP%.
            WorkingDirectory = Directory.CreateDirectory(Path.GetDirectoryName(Settings.DefaultPath)!).FullName,
            UseShellExecute = false,
            CreateNoWindow = true,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            StandardOutputEncoding = System.Text.Encoding.UTF8,
        };
        using var p = Process.Start(info)!;
        using var limit = CancellationTokenSource.CreateLinkedTokenSource(ct);
        limit.CancelAfter(TimeSpan.FromSeconds(30));
        try
        {
            p.StandardInput.Close();
            var errors = p.StandardError.ReadToEndAsync(limit.Token);
            var output = await p.StandardOutput.ReadToEndAsync(limit.Token);
            await errors;
            await p.WaitForExitAsync(limit.Token);
            return output;
        }
        catch (OperationCanceledException)
        {
            try { p.Kill(entireProcessTree: true); } catch (InvalidOperationException) { }
            throw;
        }
    }

    static IEnumerable<string> SearchPath() =>
        (Environment.GetEnvironmentVariable("PATH") ?? "").Split(';', StringSplitOptions.RemoveEmptyEntries)
            .Append(Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".local", "bin"));

    public static string? FindClaude(IEnumerable<string> dirs) =>
        dirs.Select(d => d.Trim('"', ' '))
            .Where(Path.IsPathFullyQualified) // a relative entry would depend on where the app was started
            .Select(d => Path.Combine(d, "claude.exe")).FirstOrDefault(File.Exists);
}
