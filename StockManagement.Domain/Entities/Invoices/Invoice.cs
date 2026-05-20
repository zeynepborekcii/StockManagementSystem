using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Customers;
using StockManagement.Domain.Entities.Identity;
using StockManagement.Domain.Entities.Suppliers;
using StockManagement.Domain.Entities.Warehouses;
using StockManagement.Domain.Enums;

namespace StockManagement.Domain.Entities.Invoices;

public sealed class Invoice : AuditableEntity
{
    public required string InvoiceNumber { get; set; }

    public InvoiceType Type { get; set; }

    public Guid? CustomerId { get; set; }

    public Customer? Customer { get; set; }

    public Guid? SupplierId { get; set; }

    public Supplier? Supplier { get; set; }

    public Guid WarehouseId { get; set; }

    public Warehouse? Warehouse { get; set; }

    public DateTime InvoiceDate { get; set; }

    public decimal Subtotal { get; set; }

    public decimal VatTotal { get; set; }

    public decimal GrandTotal { get; set; }

    public string? Notes { get; set; }

    public Guid? CreatedByUserId { get; set; }

    public ApplicationUser? CreatedByUser { get; set; }

    public ICollection<InvoiceLine> Lines { get; set; } = [];
}
