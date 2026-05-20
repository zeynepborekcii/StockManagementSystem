using Microsoft.AspNetCore.Identity;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Entities.Notifications;
using StockManagement.Domain.Entities.ReplenishmentRequests;
using StockManagement.Domain.Entities.Security;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Domain.Entities.Identity;

public sealed class ApplicationUser : IdentityUser<Guid>
{
    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? AvatarUrl { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<UserWarehouseMapping> UserWarehouseMappings { get; set; } = [];

    public ICollection<Notification> Notifications { get; set; } = [];

    public ICollection<ReplenishmentRequest> ReplenishmentRequests { get; set; } = [];

    public ICollection<ReplenishmentRequest> ApprovedReplenishmentRequests { get; set; } = [];

    public ICollection<StockMovement> StockMovements { get; set; } = [];

    public ICollection<Invoice> Invoices { get; set; } = [];
}
