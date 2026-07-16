namespace RequestHub.Domain.Common;

/// <summary>
/// Base columns every aggregate root carries, so
/// the same identity + audit + sync story works if this app ever goes offline-first:
///
/// - <see cref="Id"/>        internal surrogate key. NEVER exposed over the API.
/// - <see cref="GlobalId"/>  sync identity (UUIDv7 — time-ordered, good for indexes).
/// - <see cref="PublicId"/>  the ONLY id that appears in routes and response bodies.
/// - audit + <see cref="IsDeleted"/> so an offline client can reconcile later
///   instead of hard-deleting a row the server hasn't seen yet.
/// - <see cref="RowVersion"/> for optimistic concurrency (last-writer-must-know).
/// </summary>
public abstract class EntityBase
{
    public long Id { get; set; }

    // Guid.CreateVersion7() (new in .NET 9) gives a sortable, timestamp-prefixed GUID.
    public Guid GlobalId { get; set; } = Guid.CreateVersion7();

    public string PublicId { get; set; } = default!;

    public DateTime CreatedAtUtc { get; set; }
    public DateTime UpdatedAtUtc { get; set; }

    // Soft delete only — see the global query filter in the EF configuration.
    public bool IsDeleted { get; set; }

    // Mapped to a SQL Server rowversion; EF uses it as a concurrency token.
    public byte[] RowVersion { get; set; } = default!;
}
