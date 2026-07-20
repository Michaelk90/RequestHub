using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Categories.DeleteCategory;

/// <summary>
/// Soft-deletes a category (sets IsDeleted; the global query filter hides it afterwards).
/// Never hard-deletes. Requests that referenced it keep their CategoryId set to null via the
/// SetNull FK behaviour. 404 when the public id is unknown (or already soft-deleted).
/// </summary>
public sealed class DeleteCategoryEndpoint(AppDbContext db)
    : EndpointWithoutRequest
{
    public override void Configure()
    {
        Delete("/categories/{publicId}"); // DELETE /api/categories/{publicId}
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        var publicId = Route<string>("publicId");

        var category = await db.Categories.FirstOrDefaultAsync(c => c.PublicId == publicId, ct);
        if (category is null)
        {
            await Send.NotFoundAsync(ct);
            return;
        }

        category.IsDeleted = true; // soft delete only
        category.UpdatedAtUtc = DateTime.UtcNow;
        await db.SaveChangesAsync(ct);

        await Send.NoContentAsync(ct);
    }
}
