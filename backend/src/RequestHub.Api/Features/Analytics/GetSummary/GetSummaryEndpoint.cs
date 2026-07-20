using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Analytics.GetSummary;

// Vertical slice: response records + endpoint live together.

/// <summary>Request counts broken down by lifecycle status, plus the grand total.</summary>
public sealed record StatusCounts(int Total, int New, int Analyzed, int Responded);

/// <summary>One point of the created-per-day trend. <c>Date</c> is a UTC calendar day.</summary>
public sealed record DailyPoint(DateOnly Date, int Count);

public sealed record AnalyticsSummaryResponse(
    StatusCounts Counts,
    IReadOnlyList<DailyPoint> Daily);

/// <summary>
/// Real dashboard analytics — NO synthetic data. Everything is computed straight from the
/// Request table with parameterised LINQ:
///   - <b>Counts</b>: how many requests sit in each lifecycle status (New / Analyzed /
///     Responded), plus the total.
///   - <b>Daily</b>: requests created per UTC calendar day (from <c>CreatedAtUtc</c>), oldest
///     first — the actual submission trend.
/// The soft-delete query filter on Request is applied automatically, so deleted rows are
/// excluded from every figure here.
/// </summary>
public sealed class GetSummaryEndpoint(AppDbContext db)
    : EndpointWithoutRequest<AnalyticsSummaryResponse>
{
    public override void Configure()
    {
        Get("/analytics/summary"); // GET /api/analytics/summary
        AllowAnonymous();          // starter only — replace with Roles(...) once auth is wired (#17)
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        // Counts per status in a single GROUP BY round-trip. Assemble in memory so a status
        // with zero rows still reports 0 (SQL GROUP BY omits empty groups).
        var byStatus = await db.Requests
            .GroupBy(r => r.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync(ct);

        int CountOf(RequestStatus s) => byStatus.FirstOrDefault(x => x.Status == s)?.Count ?? 0;

        var counts = new StatusCounts(
            Total: byStatus.Sum(x => x.Count),
            New: CountOf(RequestStatus.New),
            Analyzed: CountOf(RequestStatus.Analyzed),
            Responded: CountOf(RequestStatus.Responded));

        // Requests created per UTC calendar day: GROUP BY the date part in SQL (translates to
        // CAST(CreatedAtUtc AS date)), then map the DateTime key to a tz-free DateOnly.
        var rawDaily = await db.Requests
            .GroupBy(r => r.CreatedAtUtc.Date)
            .Select(g => new { Day = g.Key, Count = g.Count() })
            .OrderBy(x => x.Day)
            .ToListAsync(ct);

        var daily = rawDaily
            .Select(x => new DailyPoint(DateOnly.FromDateTime(x.Day), x.Count))
            .ToList();

        Response = new AnalyticsSummaryResponse(counts, daily);
    }
}
