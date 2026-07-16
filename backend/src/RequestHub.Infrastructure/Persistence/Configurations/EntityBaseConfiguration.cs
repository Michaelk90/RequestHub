using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RequestHub.Domain.Common;

namespace RequestHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Shared mapping for everything on <see cref="EntityBase"/> — identity, audit,
/// concurrency and soft-delete. Every entity configuration derives from this so the
/// rules live in ONE place and can never drift per-entity (e.g. the PublicId length
/// is enforced here, not copy-pasted into each configuration).
///
/// Derived configurations override <see cref="Configure"/>, call <c>base.Configure(builder)</c>
/// first, then map their own columns.
/// </summary>
public abstract class EntityBaseConfiguration<T> : IEntityTypeConfiguration<T>
    where T : EntityBase
{
    public virtual void Configure(EntityTypeBuilder<T> builder)
    {
        builder.HasKey(e => e.Id);
        builder.Property(e => e.Id).ValueGeneratedOnAdd();

        // PublicId is the API-facing id. Length must fit the generated shape:
        // a type prefix (e.g. "prod_", "req_") + a Guid ":N" (32 hex) = up to ~37 chars.
        builder.Property(e => e.PublicId).HasMaxLength(40).IsRequired();
        builder.HasIndex(e => e.PublicId).IsUnique();

        builder.Property(e => e.GlobalId).IsRequired();
        builder.HasIndex(e => e.GlobalId).IsUnique();

        // Millisecond precision everywhere (one datetime precision, no mixing).
        builder.Property(e => e.CreatedAtUtc).HasColumnType("datetime2(3)");
        builder.Property(e => e.UpdatedAtUtc).HasColumnType("datetime2(3)");

        builder.Property(e => e.RowVersion).IsRowVersion();

        // Soft-delete global filter: IsDeleted rows vanish from EVERY query automatically.
        builder.HasQueryFilter(e => !e.IsDeleted);
    }
}
