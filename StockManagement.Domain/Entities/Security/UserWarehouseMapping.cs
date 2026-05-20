using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Domain.Entities.Warehouses;
using StockManagement.Domain.Enums;

namespace StockManagement.Domain.Entities.Security;

public sealed class UserWarehouseMapping : AuditableEntity
{
    public Guid UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public Guid WarehouseId { get; set; }

    public Warehouse? Warehouse { get; set; }

    public UserWarehouseAccessLevel AccessLevel { get; set; } = UserWarehouseAccessLevel.Viewer;

    public bool IsDefault { get; set; }

    public bool IsActive { get; set; } = true;
}
