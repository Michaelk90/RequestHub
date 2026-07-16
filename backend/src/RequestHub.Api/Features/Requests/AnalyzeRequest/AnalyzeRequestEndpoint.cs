using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Domain.Abstractions;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Requests.AnalyzeRequest;

public sealed record AnalyzeRequestResponse(
    string PublicId,
    string? Summary,
    string? Category,
    string? Priority,
    string? SuggestedResponse,
    string Status);

/// <summary>
/// Runs AI analysis on an existing request: loads it, calls <see cref="IRequestAnalyzer"/>,
/// and on success saves the four AI fields and moves Status to Analyzed.
///
/// Error handling (the germ of #6): if the analyzer fails it returns null — we do NOT
/// crash, do NOT touch the request, and return a controlled 502 so the client sees a clean
/// error while the app stays alive.
/// </summary>
public sealed class AnalyzeRequestEndpoint(AppDbContext db, IRequestAnalyzer analyzer)
    : EndpointWithoutRequest<AnalyzeRequestResponse>
{
    public override void Configure()
    {
        Post("/requests/{publicId}/analyze"); // POST /api/requests/{publicId}/analyze
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var publicId = Route<string>("publicId");

        var request = await db.Requests.FirstOrDefaultAsync(r => r.PublicId == publicId, ct);
        if (request is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        var analysis = await analyzer.AnalyzeAsync(request.Title, request.Content, ct);
        if (analysis is null)
        {
            // Controlled failure — the request is left in its previous state.
            await Send.StringAsync(
                "AI analysis is temporarily unavailable. Please try again later.",
                StatusCodes.Status502BadGateway,
                cancellation: ct);
            return;
        }

        request.Summary = analysis.Summary;
        request.Category = analysis.Category;
        request.Priority = analysis.Priority;
        request.SuggestedResponse = analysis.SuggestedResponse;
        request.Status = RequestStatus.Analyzed;
        request.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        Response = new AnalyzeRequestResponse(
            request.PublicId,
            request.Summary,
            request.Category,
            request.Priority,
            request.SuggestedResponse,
            request.Status.ToString());
    }
}
