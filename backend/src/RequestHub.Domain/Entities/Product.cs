using RequestHub.Domain.Common;

namespace RequestHub.Domain.Entities;

/// <summary>
/// A sellable product. Singular table name ("Product", not "Products") per the
/// naming convention. Inherits the identity + audit columns from EntityBase.
/// </summary>
public sealed class Product : EntityBase
{
    public string Name { get; set; } = default!;
    public string Sku { get; set; } = default!;
    public decimal Price { get; set; }
}
