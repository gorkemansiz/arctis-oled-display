using System.Text.Json;
using ArctisOledDisplay.Data;

namespace ArctisOledDisplay.Tests;

public class ClaudeUsageTests
{
    static readonly TimeSpan Tr = TimeSpan.FromHours(3);
    static readonly DateTimeOffset Now = new(2026, 12, 22, 9, 10, 0, Tr);

    // Captured from `claude -p /usage` 2.1.341, shortened.
    const string Real = """
        You are currently using your subscription to power your Claude Code usage

        Current session: 12% used · 1h 5m of 5h · resets Dec 22, 1pm (Africa/Nairobi)
        Current week (all models): 33% used · day 5 of 7 · resets Dec 24, 10am (Africa/Nairobi)

        Last 24h · 622 requests · 4 sessions
          95%  Check which models your subagents use
        """;

    static string Json(string result, double cost = 0, int apiMs = 0, bool error = false) =>
        JsonSerializer.Serialize(new { result, total_cost_usd = cost, duration_api_ms = apiMs, is_error = error });

    [Fact]
    public void Reads_both_windows_from_real_output()
    {
        var r = ClaudeUsage.Parse(Json(Real), Now);
        Assert.Equal(UsageStatus.Ok, r.Status);
        Assert.Equal(new UsageWindow(12, new(2026, 12, 22, 13, 0, 0, Tr)), r.Snapshot!.Session);
        Assert.Equal(new UsageWindow(33, new(2026, 12, 24, 10, 0, 0, Tr)), r.Snapshot.Week);
    }

    [Fact]
    public void Reads_minutes_and_rolls_over_the_year()
    {
        var now = new DateTimeOffset(2026, 12, 30, 9, 0, 0, Tr);
        var r = ClaudeUsage.Parse(Json("Current week (all models): 5% used · resets Jan 2, 1:30pm (Africa/Nairobi)"), now);
        Assert.Equal(new DateTimeOffset(2027, 1, 2, 13, 30, 0, Tr), r.Snapshot!.Week!.ResetsAt);
    }

    [Fact]
    public void Time_without_a_date_means_its_next_occurrence()
    {
        var r = ClaudeUsage.Parse(Json("Current session: 5% used · resets 12am (Africa/Nairobi)"), Now);
        Assert.Equal(new DateTimeOffset(2026, 12, 23, 0, 0, 0, Tr), r.Snapshot!.Session!.ResetsAt);
    }

    [Fact]
    public void Missing_reset_time_still_gives_the_percent()
    {
        var r = ClaudeUsage.Parse(Json("Current session: 0% used"), Now);
        Assert.Equal(new UsageWindow(0, null), r.Snapshot!.Session);
        Assert.Null(r.Snapshot.Week);
    }

    [Theory]
    [InlineData("")]
    [InlineData("not json")]
    [InlineData("[]")]
    [InlineData("{}")]
    public void Broken_output_gives_no_snapshot(string stdout)
    {
        var r = ClaudeUsage.Parse(stdout, Now);
        Assert.Equal(UsageStatus.Failed, r.Status);
        Assert.Null(r.Snapshot);
    }

    [Fact]
    public void Error_reply_gives_no_snapshot() =>
        Assert.Equal(UsageStatus.Failed, ClaudeUsage.Parse(Json("Failed to authenticate", error: true), Now).Status);

    [Theory]
    [InlineData(0.18, 0)]
    [InlineData(0, 4375)]
    public void A_reply_that_reached_the_model_is_reported_as_billed(double cost, int apiMs) =>
        Assert.Equal(UsageStatus.Billed, ClaudeUsage.Parse(Json(Real, cost, apiMs), Now).Status);

    [Fact]
    public async Task Polling_stops_for_good_after_a_billed_reply()
    {
        int calls = 0;
        var usage = new ClaudeUsage(_ => { calls++; return Task.FromResult(Json("hi", 0.18, 10)); });
        await usage.RefreshIfDueAsync(Now, default);
        await usage.RefreshIfDueAsync(Now.AddHours(1), default);
        Assert.Equal(1, calls);
        Assert.Null(usage.Snapshot);
    }

    [Fact]
    public async Task Asks_every_five_minutes_and_keeps_the_last_good_answer()
    {
        var replies = new Queue<string>([Json(Real), "broken"]);
        int calls = 0;
        var usage = new ClaudeUsage(_ => { calls++; return Task.FromResult(replies.Dequeue()); });
        await usage.RefreshIfDueAsync(Now, default);
        await usage.RefreshIfDueAsync(Now.AddMinutes(4), default);
        Assert.Equal(1, calls);
        await usage.RefreshIfDueAsync(Now.AddMinutes(5), default);
        Assert.Equal(2, calls);
        Assert.Equal(Now, usage.Snapshot!.FetchedAt);
    }

    [Fact]
    public async Task A_crashing_command_is_a_failure_not_an_exception()
    {
        var usage = new ClaudeUsage(_ => throw new InvalidOperationException("no claude"));
        await usage.RefreshIfDueAsync(Now, default);
        Assert.Equal(UsageStatus.Failed, usage.Status);
    }
}
