using FastEndpoints;
using Microsoft.EntityFrameworkCore;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Products.GetProducts;

public sealed record ProductListItem(string PublicId, string Name, string Sku, decimal Price);

/// <summary>
/// No input model, so we use <c>EndpointWithoutRequest&lt;TResponse&gt;</c>.
/// </summary>
public sealed class GetProductsEndpoint(AppDbContext db)
    : EndpointWithoutRequest<IReadOnlyList<ProductListItem>>
{
    public override void Configure()
    {
        Get("/products"); // GET /api/products
        AllowAnonymous();
    }

    public override async Task HandleAsync(CancellationToken ct)
    {
        // Project straight into the response shape in the SQL query — no mapper library
        // (inline LINQ projections instead of a mapper library like AutoMapper). The soft-delete
        // filter from ProductConfiguration is applied automatically, so deleted rows never appear.
        Response = await db.Products
            .OrderByDescending(p => p.CreatedAtUtc)
            .Select(p => new ProductListItem(p.PublicId, p.Name, p.Sku, p.Price))
            .ToListAsync(ct);
    }
}
