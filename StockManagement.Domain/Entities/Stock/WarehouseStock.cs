using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Products;
using StockManagement.Domain.Entities.Warehouses;

namespace StockManagement.Domain.Entities.Stock;

public sealed class WarehouseStock : AuditableEntity
{
    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid WarehouseId { get; set; }

    public Warehouse? Warehouse { get; set; }

    public decimal QuantityOnHand { get; set; }

    public decimal QuantityReserved { get; set; }

    public DateTime? LastCountedOnUtc { get; set; }
}
