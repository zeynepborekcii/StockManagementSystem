using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Customers;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Domain.Entities.Products;
using StockManagement.Domain.Entities.Suppliers;
using StockManagement.Domain.Entities.Warehouses;
using StockManagement.Domain.Enums;

namespace StockManagement.Domain.Entities.Stock;

public sealed class StockMovement : AuditableEntity
{
    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid WarehouseId { get; set; }

    public Warehouse? Warehouse { get; set; }

    public Guid? SourceWarehouseId { get; set; }

    public Warehouse? SourceWarehouse { get; set; }

    public Guid? DestinationWarehouseId { get; set; }

    public Warehouse? DestinationWarehouse { get; set; }

    public StockMovementType MovementType { get; set; }

    public StockOperationType OperationType { get; set; } = StockOperationType.Other;

    public decimal Quantity { get; set; }

    public string? ReferenceNumber { get; set; }

    public string? Reason { get; set; }

    public Guid? PerformedByUserId { get; set; }

    public ApplicationUser? PerformedByUser { get; set; }

    public Guid? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    public Guid? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    public DateTime OccurredOnUtc { get; set; }
}
