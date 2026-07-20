using System.Net;
using System.Net.Http.Json;
using Xunit;

namespace RequestHub.Tests.Integration;

/// <summary>
/// Exercises GET /api/analytics/summary. The "Api" collection shares ONE database and runs
/// its tests sequentially, so the shared totals are non-deterministic in the absolute — every
/// assertion here is therefore either a structural invariant (totals add up, days are sorted)
/// or a DELTA measured around a known mutation (baseline → act → re-read).
/// </summary>
[Collection("Api")]
public sealed class AnalyticsApiTests(ApiFactory factory)
{
    private readonly HttpClient _client = factory.CreateClient();

    private async Task<SummaryDto> GetSummaryAsync()
    {
        var res = await _client.GetAsync("/api/analytics/summary");
        res.EnsureSuccessStatusCode();
        var body = await res.Content.ReadFromJsonAsync<SummaryDto>();
        Assert.NotNull(body);
        return body!;
    }

    private async Task<string> CreateAsync(string title, string content)
    {
        var res = await _client.PostAsJsonAsync("/api/requests", new { Title = title, Content = content });
        Assert.Equal(HttpStatusCode.Created, res.StatusCode);
        var body = await res.Content.ReadFromJsonAsync<CreatedDto>();
        return body!.PublicId;
    }

    private async Task AnalyzeAsync(string publicId)
    {
        var res = await _client.PostAsync($"/api/requests/{publicId}/analyze", null);
        res.EnsureSuccessStatusCode();
    }

    private static int TodayCount(SummaryDto s, DateOnly today) =>
        s.Daily.FirstOrDefault(d => d.Date == today)?.Count ?? 0;

    [Fact]
    public async Task Summary_ReturnsConsistentShape_TotalsAddUp_AndDaysSorted()
    {
        // Guarantee at least one row so the invariants are meaningful.
        await CreateAsync("Analytics shape probe", "some content");

        var s = await GetSummaryAsync();

        // Per-status counts must sum to the total.
        Assert.Equal(s.Counts.Total, s.Counts.New + s.Counts.Analyzed + s.Counts.Responded);

        // Every request lands in exactly one day bucket, so the daily counts sum to the total.
        Assert.Equal(s.Counts.Total, s.Daily.Sum(d => d.Count));

        // Daily series is ordered oldest-first.
        var dates = s.Daily.Select(d => d.Date).ToList();
        Assert.Equal(dates.OrderBy(d => d).ToList(), dates);
    }

    [Fact]
    public async Task Summary_AfterCreate_IncrementsTotalAndNewOnly()
    {
        var before = await GetSummaryAsync();

        await CreateAsync("Fresh request for analytics", "content");

        var after = await GetSummaryAsync();

        Assert.Equal(before.Counts.Total + 1, after.Counts.Total);
        Assert.Equal(before.Counts.New + 1, after.Counts.New);
        Assert.Equal(before.Counts.Analyzed, after.Counts.Analyzed);
        Assert.Equal(before.Counts.Responded, after.Counts.Responded);
    }

    [Fact]
    public async Task Summary_AfterAnalyze_MovesOneFromNewToAnalyzed()
    {
        var before = await GetSummaryAsync();

        var id = await CreateAsync("Analyze me for analytics", "content"); // New +1
        await AnalyzeAsync(id);                                            // New -1, Analyzed +1

        var after = await GetSummaryAsync();

        Assert.Equal(before.Counts.Total + 1, after.Counts.Total);
        Assert.Equal(before.Counts.New, after.Counts.New);            // net zero: created then analyzed
        Assert.Equal(before.Counts.Analyzed + 1, after.Counts.Analyzed);
        Assert.Equal(before.Counts.Responded, after.Counts.Responded);
    }

    [Fact]
    public async Task Summary_Daily_IncrementsTodaysBucketOnCreate()
    {
        var today = DateOnly.FromDateTime(DateTime.UtcNow);

        var before = await GetSummaryAsync();
        var beforeToday = TodayCount(before, today);

        await CreateAsync("Trend point for today", "content");

        var after = await GetSummaryAsync();
        Assert.Equal(beforeToday + 1, TodayCount(after, today));
        Assert.Contains(after.Daily, d => d.Date == today);
    }

    private sealed record SummaryDto(CountsDto Counts, List<DailyDto> Daily);
    private sealed record CountsDto(int Total, int New, int Analyzed, int Responded);
    private sealed record DailyDto(DateOnly Date, int Count);
    private sealed record CreatedDto(string PublicId);
}
