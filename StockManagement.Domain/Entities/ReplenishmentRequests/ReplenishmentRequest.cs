using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Domain.Entities.Products;
using StockManagement.Domain.Entities.Suppliers;
using StockManagement.Domain.Entities.Warehouses;
using StockManagement.Domain.Enums;

namespace StockManagement.Domain.Entities.ReplenishmentRequests;

public sealed class ReplenishmentRequest : AuditableEntity
{
    public ReplenishmentRequestType Type { get; set; }

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid TargetWarehouseId { get; set; }

    public Warehouse? TargetWarehouse { get; set; }

    public Guid? SourceWarehouseId { get; set; }

    public Warehouse? SourceWarehouse { get; set; }

    public Guid? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    public decimal RequestedQuantity { get; set; }

    public ReplenishmentRequestStatus Status { get; set; } = ReplenishmentRequestStatus.PendingApproval;

    public Guid? RequestedByUserId { get; set; }

    public ApplicationUser? RequestedByUser { get; set; }

    public DateTime RequestedOnUtc { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public ApplicationUser? ApprovedByUser { get; set; }

    public DateTime? ApprovedOnUtc { get; set; }

    public DateTime? ExpectedDeliveryDateUtc { get; set; }

    public string? Note { get; set; }
}
