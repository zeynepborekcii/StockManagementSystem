using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Entities.ReplenishmentRequests;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Domain.Entities.Suppliers;

public sealed class Supplier : AuditableEntity
{
    public required string Name { get; set; }

    public string? ContactPerson { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? TaxNumber { get; set; }

    public string? Address { get; set; }

    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<ReplenishmentRequest> ReplenishmentRequests { get; set; } = [];

    public ICollection<StockMovement> StockMovements { get; set; } = [];

    public ICollection<Invoice> Invoices { get; set; } = [];
}
