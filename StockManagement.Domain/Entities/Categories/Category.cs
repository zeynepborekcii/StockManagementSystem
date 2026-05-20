using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Products;

namespace StockManagement.Domain.Entities.Categories;

public sealed class Category : AuditableEntity
{
    public required string Name { get; set; }

    public string? Description { get; set; }

    public decimal VatRate { get; set; } = 20m;

    public bool IsActive { get; set; } = true;

    public ICollection<Product> Products { get; set; } = [];
}
