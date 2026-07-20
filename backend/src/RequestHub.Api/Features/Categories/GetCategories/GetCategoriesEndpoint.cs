using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Categories.GetCategories;

public sealed record CategoryListItem(string PublicId, string Name);

/// <summary>
/// Lists categories alphabetically. The soft-delete filter from CategoryConfiguration
/// hides deleted rows automatically.
/// </summary>
public sealed class GetCategoriesEndpoint(AppDbContext db)
    : EndpointWithoutRequest<IReadOnlyList<CategoryListItem>>
{
    public override void Configure()
    {
        Get("/categories"); // GET /api/categories
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        Response = await db.Categories
            .OrderBy(c => c.Name)
            .Select(c => new CategoryListItem(c.PublicId, c.Name))
            .ToListAsync(ct);
    }
}
