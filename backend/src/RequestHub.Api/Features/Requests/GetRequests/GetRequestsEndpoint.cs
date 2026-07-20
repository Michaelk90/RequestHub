using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Requests.GetRequests;

// Vertical slice: query model + validator + response + endpoint live together.

public sealed record RequestListItem(
    string PublicId,
    string Title,
    string Content,
    string? Category,
    string? Priority,
    string? Summary,
    string? SuggestedResponse,
    string? FinalResponse,
    string Status,
    DateTime CreatedAtUtc);

/// <summary>
/// Optional search / filter / sort / pagination inputs, all bound from the query string.
/// EVERY field is optional: with none supplied the endpoint behaves exactly as before —
/// all (non-deleted) requests, newest first, as a plain JSON array.
/// </summary>
public sealed class GetRequestsRequest
{
    public string? Q { get; set; }         // free-text search over Title + Content
    public string? Status { get; set; }    // exact status filter: New | Analyzed | Responded
    public string? Category { get; set; }  // exact category filter
    public string? Priority { get; set; }  // exact priority filter
    public string? Sort { get; set; }      // createdAt:desc (default) | createdAt:asc | title:asc | title:desc
    public int? Page { get; set; }         // 1-based; only applied when PageSize is supplied
    public int? PageSize { get; set; }     // when omitted, ALL matching rows are returned (current behaviour)
}

/// <summary>
/// Validates only the constrained inputs, and only when supplied — so a bare
/// GET /api/requests never trips validation. Invalid values come back as RFC 7807 400s.
/// </summary>
public sealed class GetRequestsValidator : Validator<GetRequestsRequest>
{
    private static readonly string[] SortOptions =
        ["createdat:desc", "createdat:asc", "title:asc", "title:desc"];

    public GetRequestsValidator()
    {
        RuleFor(x => x.Page)
            .GreaterThanOrEqualTo(1)
            .When(x => x.Page.HasValue);

        RuleFor(x => x.PageSize)
            .InclusiveBetween(1, 200)
            .When(x => x.PageSize.HasValue);

        RuleFor(x => x.Status)
            .Must(s => Enum.TryParse<RequestStatus>(s, ignoreCase: true, out _))
            .WithMessage("status must be one of: New, Analyzed, Responded.")
            .When(x => !string.IsNullOrWhiteSpace(x.Status));

        RuleFor(x => x.Sort)
            .Must(s => SortOptions.Contains(s!.ToLowerInvariant()))
            .WithMessage("sort must be one of: createdAt:desc, createdAt:asc, title:asc, title:desc.")
            .When(x => !string.IsNullOrWhiteSpace(x.Sort));
    }
}

/// <summary>
/// List requests with OPTIONAL search / filter / sort / pagination. The response body stays a
/// plain JSON ARRAY of <see cref="RequestListItem"/> (unchanged shape) so existing clients keep
/// working; the total row count (after filters, before paging) is returned in the
/// <c>X-Total-Count</c> response header. All filters are parameterised LINQ — no string SQL —
/// and the soft-delete query filter from RequestConfiguration is applied automatically.
/// </summary>
public sealed class GetRequestsEndpoint(AppDbContext db)
    : Endpoint<GetRequestsRequest, IReadOnlyList<RequestListItem>>
{
    public override void Configure()
    {
        Get("/requests"); // GET /api/requests
        AllowAnonymous();
    }

    public override async Task HandleAsync(GetRequestsRequest req, CancellationToken ct)
    {
        var query = db.Requests.AsQueryable();

        // --- Filters: all optional, all parameterised (EF turns Contains/== into LIKE/= params). ---
        if (!string.IsNullOrWhiteSpace(req.Q))
        {
            var term = req.Q.Trim();
            query = query.Where(r => r.Title.Contains(term) || r.Content.Contains(term));
        }

        // Validated above, so TryParse always succeeds here — but stay defensive.
        if (!string.IsNullOrWhiteSpace(req.Status)
            && Enum.TryParse<RequestStatus>(req.Status, ignoreCase: true, out var status))
        {
            query = query.Where(r => r.Status == status);
        }

        if (!string.IsNullOrWhiteSpace(req.Category))
        {
            var category = req.Category.Trim();
            query = query.Where(r => r.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(req.Priority))
        {
            var priority = req.Priority.Trim();
            query = query.Where(r => r.Priority == priority);
        }

        // --- Sort: default is newest-first (same as before). Id is a stable tiebreaker so
        //     pagination is deterministic even when CreatedAtUtc values collide (e.g. the seed). ---
        query = (req.Sort?.ToLowerInvariant()) switch
        {
            "createdat:asc" => query.OrderBy(r => r.CreatedAtUtc).ThenBy(r => r.Id),
            "title:asc" => query.OrderBy(r => r.Title).ThenByDescending(r => r.Id),
            "title:desc" => query.OrderByDescending(r => r.Title).ThenByDescending(r => r.Id),
            _ => query.OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id),
        };

        // Total AFTER filtering, BEFORE paging — surfaced for the client's pager. Always set,
        // even when no pagination is requested, so the client can rely on it.
        var total = await query.CountAsync(ct);
        HttpContext.Response.Headers["X-Total-Count"] = total.ToString();

        // --- Pagination: only when PageSize is supplied; otherwise return everything. ---
        if (req.PageSize is { } pageSize)
        {
            var page = req.Page ?? 1;
            query = query.Skip((page - 1) * pageSize).Take(pageSize);
        }

        // Project straight into the response shape — no mapper library.
        Response = await query
            .Select(r => new RequestListItem(
                r.PublicId,
                r.Title,
                r.Content,
                r.Category,
                r.Priority,
                r.Summary,
                r.SuggestedResponse,
                r.FinalResponse,
                r.Status.ToString(),
                r.CreatedAtUtc))
            .ToListAsync(ct);
    }
}
