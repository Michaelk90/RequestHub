using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RequestHub.Domain.Entities;

namespace RequestHub.Infrastructure.Persistence.Configurations;

/// <summary>
/// Maps <see cref="Request"/> to the "Request" table. Identity/audit/soft-delete come
/// from <see cref="EntityBaseConfiguration{T}"/>; only the Request-specific columns live here.
/// </summary>
public sealed class RequestConfiguration : EntityBaseConfiguration<Request>
{
    public override void Configure(EntityTypeBuilder<Request> builder)
    {
        base.Configure(builder); // identity, audit, PublicId/GlobalId, rowversion, soft-delete

        builder.ToTable("Request"); // singular, PascalCase

        // Submitter-provided. Title max length MUST match the validator at the endpoint.
        builder.Property(r => r.Title).HasMaxLength(200).IsRequired();
        builder.Property(r => r.Content).IsRequired(); // free text → nvarchar(max)

        // AI fields — nullable, filled in by analysis later.
        builder.Property(r => r.Category).HasMaxLength(64);
        builder.Property(r => r.Priority).HasMaxLength(64);
        builder.Property(r => r.Summary);           // nvarchar(max)
        builder.Property(r => r.SuggestedResponse);  // nvarchar(max)
        builder.Property(r => r.FinalResponse);      // nvarchar(max)

        // Persist the enum as its NAME, not its ordinal — readable rows, reorder-safe.
        builder.Property(r => r.Status)
            .HasConversion<string>()
            .HasMaxLength(20)
            .IsRequired();

        // Optional link to a curated Category. No navigation property (keeps the free-text
        // Category string unambiguous); SetNull so deleting a Category doesn't delete requests.
        builder.HasOne<Category>()
            .WithMany()
            .HasForeignKey(r => r.CategoryId)
            .OnDelete(DeleteBehavior.SetNull);
    }
}
