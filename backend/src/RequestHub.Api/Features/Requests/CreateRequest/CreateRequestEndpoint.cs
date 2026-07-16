using FastEndpoints;
using FluentValidation;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Requests.CreateRequest;

// Vertical slice: request + validator + response + endpoint live together.

public sealed class CreateRequestRequest
{
    public string Title { get; set; } = default!;
    public string Content { get; set; } = default!;
}

public sealed record CreateRequestResponse(string PublicId, string Title, string Content, string Status);

/// <summary>
/// Only the submitter-provided fields are validated. The AI fields are not accepted from
/// the client — they are populated later by analysis.
/// </summary>
public sealed class CreateRequestValidator : Validator<CreateRequestRequest>
{
    public CreateRequestValidator()
    {
        // Title max length MUST match the DB column length in RequestConfiguration.
        RuleFor(x => x.Title).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Content).NotEmpty();
    }
}

public sealed class CreateRequestEndpoint(AppDbContext db)
    : Endpoint<CreateRequestRequest, CreateRequestResponse>
{
    public override void Configure()
    {
        Post("/requests"); // final route: POST /api/requests (global prefix)
        AllowAnonymous();   // starter only — replace with Roles(...) once auth is wired
    }

    public override async Task HandleAsync(CreateRequestRequest req, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var request = new Request
        {
            PublicId = $"req_{Guid.CreateVersion7():N}",
            Title = req.Title,
            Content = req.Content,
            Status = RequestStatus.New, // AI fields stay null until analysis runs
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        db.Requests.Add(request);
        await db.SaveChangesAsync(ct);

        HttpContext.Response.StatusCode = StatusCodes.Status201Created;
        HttpContext.Response.Headers.Location = $"/api/requests/{request.PublicId}";
        Response = new CreateRequestResponse(
            request.PublicId, request.Title, request.Content, request.Status.ToString());
    }
}
