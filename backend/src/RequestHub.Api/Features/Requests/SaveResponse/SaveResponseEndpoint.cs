using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Requests.SaveResponse;

// Vertical slice: request + validator + response + endpoint live together.

public sealed class SaveResponseRequest
{
    // The route parameter is bound from the URL; only the body field is sent by the client.
    public string PublicId { get; set; } = default!;
    public string FinalResponse { get; set; } = default!;
}

public sealed record SaveResponseResponse(string PublicId, string FinalResponse, string Status);

/// <summary>
/// Only the human-edited FinalResponse is accepted. FinalResponse is nvarchar(max) in the DB,
/// so there is no MaximumLength to mirror here — just require it to be non-empty.
/// </summary>
public sealed class SaveResponseValidator : Validator<SaveResponseRequest>
{
    public SaveResponseValidator()
    {
        RuleFor(x => x.FinalResponse).NotEmpty();
    }
}

/// <summary>
/// Saves the final (human-authored) response for a request and moves Status to Responded.
/// This closes the create → analyze → respond cycle. The AI fields are untouched — the agent
/// may have edited the suggested response before saving, but that is the client's concern.
/// Returns 404 when the id is unknown (or the row is soft-deleted).
/// </summary>
public sealed class SaveResponseEndpoint(AppDbContext db)
    : Endpoint<SaveResponseRequest, SaveResponseResponse>
{
    public override void Configure()
    {
        Put("/requests/{publicId}/response"); // PUT /api/requests/{publicId}/response
        AllowAnonymous();
    }

    public override async Task HandleAsync(SaveResponseRequest req, CancellationToken ct)
    {
        var request = await db.Requests.FirstOrDefaultAsync(r => r.PublicId == req.PublicId, ct);
        if (request is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        request.FinalResponse = req.FinalResponse;
        request.Status = RequestStatus.Responded;
        request.UpdatedAtUtc = DateTime.UtcNow;

        await db.SaveChangesAsync(ct);

        Response = new SaveResponseResponse(
            request.PublicId, request.FinalResponse, request.Status.ToString());
    }
}
