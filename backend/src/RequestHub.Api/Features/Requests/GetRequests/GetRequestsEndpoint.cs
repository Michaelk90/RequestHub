using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Requests.GetRequests;

public sealed record RequestListItem(
    string PublicId,
    string Title,
    string Content,
    string? Category,
    string? Priority,
    string? Summary,
    string? SuggestedResponse,
    string? FinalResponse,
    string Status);

/// <summary>
/// No input model, so we use <c>EndpointWithoutRequest&lt;TResponse&gt;</c>.
/// </summary>
public sealed class GetRequestsEndpoint(AppDbContext db)
    : EndpointWithoutRequest<IReadOnlyList<RequestListItem>>
{
    public override void Configure()
    {
        Get("/requests"); // GET /api/requests
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        // Project straight into the response shape — no mapper library. The soft-delete
        // filter from RequestConfiguration is applied automatically.
        Response = await db.Requests
            .OrderByDescending(r => r.CreatedAtUtc)
            .Select(r => new RequestListItem(
                r.PublicId,
                r.Title,
                r.Content,
                r.Category,
                r.Priority,
                r.Summary,
                r.SuggestedResponse,
                r.FinalResponse,
                r.Status.ToString()))
            .ToListAsync(ct);
    }
}
