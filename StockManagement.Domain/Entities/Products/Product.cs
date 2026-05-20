using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Categories;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Entities.ReplenishmentRequests;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Domain.Entities.Products;

public sealed class Product : AuditableEntity
{
    public required string Name { get; set; }

    public Guid CategoryId { get; set; }

    public Category? Category { get; set; }

    public required string SKU { get; set; }

    public string? Barcode { get; set; }

    public string? Description { get; set; }

    public string? Brand { get; set; }

    public string? Color { get; set; }

    public string? Size { get; set; }

    public string? Dimension { get; set; }

    public decimal CriticalStockLevel { get; set; }

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; } = true;

    public string? ImageUrl { get; set; }

    public string? ImageSource { get; set; }

    public string? ImageFileName { get; set; }

    public string? Note { get; set; }

    public ICollection<WarehouseStock> WarehouseStocks { get; set; } = [];

    public ICollection<StockMovement> StockMovements { get; set; } = [];

    public ICollection<ReplenishmentRequest> ReplenishmentRequests { get; set; } = [];

    public ICollection<InvoiceLine> InvoiceLines { get; set; } = [];
}
