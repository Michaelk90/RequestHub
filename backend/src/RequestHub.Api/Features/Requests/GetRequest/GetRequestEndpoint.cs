using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Requests.GetRequest;

public sealed record RequestDetailResponse(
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
/// View a single request by its PublicId. No input model, so the route parameter is
/// read with <c>Route&lt;string&gt;</c>. Returns 404 when the id is unknown (or the row is
/// soft-deleted, since the global query filter hides it).
/// </summary>
public sealed class GetRequestEndpoint(AppDbContext db)
    : EndpointWithoutRequest<RequestDetailResponse>
{
    public override void Configure()
    {
        Get("/requests/{publicId}"); // GET /api/requests/{publicId}
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var publicId = Route<string>("publicId");

        var detail = await db.Requests
            .Where(r => r.PublicId == publicId)
            .Select(r => new RequestDetailResponse(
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
            .FirstOrDefaultAsync(ct);

        if (detail is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        Response = detail;
    }
}
