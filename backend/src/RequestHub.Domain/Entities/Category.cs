using RequestHub.Domain.Common;

namespace RequestHub.Domain.Entities;

/// <summary>
/// A curated, CRUD-managed category a request can be assigned to. Singular table name
/// ("Category"). This is distinct from <see cref="Request.Category"/> — that is the free-text
/// label the AI suggests; this is the managed list a human picks from. PublicId prefix "cat_".
/// Inherits identity + audit columns from EntityBase.
/// </summary>
public sealed class Category : EntityBase
{
    public string Name { get; set; } = default!;
}
