namespace StockManagement.Application.Products.Dtos;

public sealed class ProductUpsertDto
{
    public required string Name { get; set; }

    public Guid CategoryId { get; set; }

    public required string SKU { get; set; }

    public decimal CriticalStockLevel { get; set; }

    public decimal UnitPrice { get; set; }

    public bool IsActive { get; set; } = true;

    public string? Barcode { get; set; }

    public string? Description { get; set; }

    public string? Brand { get; set; }

    public string? Color { get; set; }

    public string? Size { get; set; }

    public string? Dimension { get; set; }

    public string? ImageUrl { get; set; }

    public string? Note { get; set; }
}
