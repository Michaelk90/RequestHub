using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RequestHub.Domain.Entities;

namespace RequestHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Product"/> to the "Product" table. One configuration class per
/// entity keeps the mapping discoverable and testable.
/// </summary>
public sealed class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.ToTable("Product"); // singular, PascalCase

        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedOnAdd();

        // PublicId is the API-facing id. Unique so a client can address a row by it.
        // Length must fit the generated shape: "prod_" (5) + Guid ":N" (32 hex) = 37 chars.
        builder.Property(p => p.PublicId).HasMaxLength(40).IsRequired();
        builder.HasIndex(p => p.PublicId).IsUnique();

        builder.Property(p => p.GlobalId).IsRequired();
        builder.HasIndex(p => p.GlobalId).IsUnique();

        // Max lengths here MUST match the validator max lengths at the endpoint.
        builder.Property(p => p.Name).HasMaxLength(200).IsRequired();
        builder.Property(p => p.Sku).HasMaxLength(64).IsRequired();
        builder.Property(p => p.Price).HasPrecision(18, 2);

        // Millisecond precision everywhere (one datetime precision, no mixing).
        builder.Property(p => p.CreatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(p => p.UpdatedAtUtc).HasColumnType("datetime2(3)");

        builder.Property(p => p.RowVersion).IsRowVersion();

        // Soft-delete global filter: IsDeleted rows vanish from EVERY query automatically.
        builder.HasQueryFilter(p => !p.IsDeleted);
    }
}
