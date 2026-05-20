using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Domain.Entities.Customers;

public sealed class Customer : AuditableEntity
{
    public required string Name { get; set; }

    public string? ContactPerson { get; set; }

    public string? Phone { get; set; }

    public string? Email { get; set; }

    public string? TaxNumber { get; set; }

    public string? Address { get; set; }

    public string? Notes { get; set; }

    public bool IsActive { get; set; } = true;

    public ICollection<StockMovement> StockMovements { get; set; } = [];

    public ICollection<Invoice> Invoices { get; set; } = [];
}
