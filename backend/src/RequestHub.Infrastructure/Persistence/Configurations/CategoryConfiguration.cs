using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RequestHub.Domain.Entities;

namespace RequestHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Category"/> to the "Category" table. Identity/audit/soft-delete come from
/// <see cref="EntityBaseConfiguration{T}"/>; only the Category-specific columns live here.
/// </summary>
public sealed class CategoryConfiguration : EntityBaseConfiguration<Category>
{
    public override void Configure(EntityTypeBuilder<Category> builder)
    {
        base.Configure(builder); // identity, audit, PublicId/GlobalId, rowversion, soft-delete

        builder.ToTable("Category"); // singular, PascalCase

        // Name max length MUST match the validator at the endpoints.
        builder.Property(c => c.Name).HasMaxLength(64).IsRequired();
    }
}
