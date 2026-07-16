using FastEndpoints;
using FluentValidation;
using RequestHub.Domain.Entities;
using RequestHub.Infrastructure.Persistence;

namespace RequestHub.Api.Features.Products.CreateProduct;

// A "vertical slice": request + validator + response + endpoint all live together,
// because they change together. This is the vertical-slice feature-folder layout.

public sealed class CreateProductRequest
{
    public string Name { get; set; } = default!;
    public string Sku { get; set; } = default!;
    public decimal Price { get; set; }
}

public sealed record CreateProductResponse(string PublicId, string Name, string Sku, decimal Price);

/// <summary>
/// FastEndpoints' <c>Validator&lt;T&gt;</c> is a thin wrapper over FluentValidation's
/// AbstractValidator. It runs automatically BEFORE HandleAsync — invalid input never
/// reaches business logic, and the client gets a 400 with the field errors.
/// </summary>
public sealed class CreateProductValidator : Validator<CreateProductRequest>
{
    public CreateProductValidator()
    {
        // Max lengths MUST match the DB column lengths in ProductConfiguration.
        RuleFor(x => x.Name).NotEmpty().MaximumLength(200);
        RuleFor(x => x.Sku).NotEmpty().MaximumLength(64);
        RuleFor(x => x.Price).GreaterThanOrEqualTo(0);
    }
}

public sealed class CreateProductEndpoint(AppDbContext db)
    : Endpoint<CreateProductRequest, CreateProductResponse>
{
    public override void Configure()
    {
        Post("/products"); // final route: POST /api/products (global prefix)
        AllowAnonymous();  // starter only — replace with Roles(...) once auth is wired
    }

    public override async Task HandleAsync(CreateProductRequest req, CancellationToken ct)
    {
        var now = DateTime.UtcNow;

        var product = new Product
        {
            // TypeID-style prefix. In production use a real TypeID library; this keeps the shape
            // (a human-readable, type-prefixed, collision-resistant public id).
            PublicId = $"prod_{Guid.CreateVersion7():N}",
            Name = req.Name,
            Sku = req.Sku,
            Price = req.Price,
            CreatedAtUtc = now,
            UpdatedAtUtc = now,
        };

        db.Products.Add(product);
        await db.SaveChangesAsync(ct);

        // Set the status + Location header, then assign Response. FastEndpoints sends it.
        HttpContext.Response.StatusCode = StatusCodes.Status201Created;
        HttpContext.Response.Headers.Location = $"/api/products/{product.PublicId}";
        Response = new CreateProductResponse(product.PublicId, product.Name, product.Sku, product.Price);
    }
}
