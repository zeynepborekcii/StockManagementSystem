using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Entities.ReplenishmentRequests;
using StockManagement.Domain.Entities.Security;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Domain.Entities.Warehouses;

public sealed class Warehouse : AuditableEntity
{
    public required string Name { get; set; }

    public required string Code { get; set; }

    public string? Description { get; set; }

    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<WarehouseStock> WarehouseStocks { get; set; } = [];

    public ICollection<StockMovement> StockMovements { get; set; } = [];

    public ICollection<Invoice> Invoices { get; set; } = [];

    public ICollection<UserWarehouseMapping> UserWarehouseMappings { get; set; } = [];

    public ICollection<ReplenishmentRequest> TargetReplenishmentRequests { get; set; } = [];

    public ICollection<ReplenishmentRequest> SourceReplenishmentRequests { get; set; } = [];
}
