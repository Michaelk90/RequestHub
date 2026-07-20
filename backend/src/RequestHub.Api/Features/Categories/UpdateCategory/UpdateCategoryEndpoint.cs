using FastEndpoints;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Categories.UpdateCategory;

public sealed class UpdateCategoryRequest
{
    // Bound from the route; only Name is sent in the body.
    public string PublicId { get; set; } = default!;
    public string Name { get; set; } = default!;
}

public sealed record UpdateCategoryResponse(string PublicId, string Name);

public sealed class UpdateCategoryValidator : Validator<UpdateCategoryRequest>
{
    public UpdateCategoryValidator()
    {
        RuleFor(x => x.Name).NotEmpty().MaximumLength(64);
    }
}

/// <summary>
/// Renames a category. 404 when the public id is unknown (or soft-deleted).
/// </summary>
public sealed class UpdateCategoryEndpoint(AppDbContext db)
    : Endpoint<UpdateCategoryRequest, UpdateCategoryResponse>
{
    public override void Configure()
    {
        Put("/categories/{publicId}"); // PUT /api/categories/{publicId}
        AllowAnonymous();
    }

    public override async Task HandleAsync(UpdateCategoryRequest req, CancellationToken ct)
    {
        var category = await db.Categories.FirstOrDefaultAsync(c => c.PublicId == req.PublicId, ct);
        if (category is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        category.Name = req.Name;
        category.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        Response = new UpdateCategoryResponse(category.PublicId, category.Name);
    }
}
