using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Domain.Entities.Products;
using StockManagement.Domain.Entities.Warehouses;
using StockManagement.Domain.Enums;

namespace StockManagement.Domain.Entities.Notifications;

public sealed class Notification : AuditableEntity
{
    public Guid? UserId { get; set; }

    public ApplicationUser? User { get; set; }

    public Guid? ProductId { get; set; }

    public Product? Product { get; set; }

    public Guid? WarehouseId { get; set; }

    public Warehouse? Warehouse { get; set; }

    public NotificationType Type { get; set; }

    public required string Title { get; set; }

    public required string Message { get; set; }

    public string? RedirectUrl { get; set; }

    public bool IsRead { get; set; }

    public DateTime? ReadOnUtc { get; set; }
}
