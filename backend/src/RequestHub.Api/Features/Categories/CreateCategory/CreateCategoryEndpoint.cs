using FastEndpoints;
using FluentValidation;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Categories.CreateCategory;

// Vertical slice: request + validator + response + endpoint live together.

public sealed class CreateCategoryRequest
{
    public string Name { get; set; } = default!;
}

public sealed record CategoryResponse(string PublicId, string Name);

public sealed class CreateCategoryValidator : Validator<CreateCategoryRequest>
{
    public CreateCategoryValidator()
    {
        // Name max length MUST match HasMaxLength in CategoryConfiguration.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(64);
    }
}

public sealed class CreateCategoryEndpoint(AppDbContext db)
    : Endpoint<CreateCategoryRequest, CategoryResponse>
{
    public override void Configure()
    {
        Post("/categories"); // POST /api/categories
        AllowAnonymous();
    }

    public override async Task HandleAsync(CreateCategoryRequest req, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var category = new Category
        {
            PublicId = $"cat_{Guid.CreateVersion7():N}",
            Name = req.Name,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        db.Categories.Add(category);
        await db.SaveChangesAsync(ct);

        HttpContext.Response.StatusCode = StatusCodes.Status201Created;
        HttpContext.Response.Headers.Location = $"/api/categories/{category.PublicId}";
        Response = new CategoryResponse(category.PublicId, category.Name);
    }
}
