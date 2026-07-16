using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RequestHub.Domain.Entities;

namespace RequestHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Product"/> to the "Product" table. Identity/audit/soft-delete come
/// from <see cref="EntityBaseConfiguration{T}"/>; only the Product-specific columns live here.
/// </summary>
public sealed class ProductConfiguration : EntityBaseConfiguration<Product>
{
    public override void Configure(EntityTypeBuilder<Product> builder)
    {
        base.Configure(builder); // identity, audit, PublicId/GlobalId, rowversion, soft-delete

        builder.ToTable("Product"); // singular, PascalCase

        // Max lengths here MUST match the validator max lengths at the endpoint.
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Sku).HasMaxLength(64).IsRequired();
        builder.Property(p => p.Price).HasPrecision(18, 2);
    }
}
