namespace StockManagement.Application.Products.Dtos;

public sealed class ProductDto
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public Guid CategoryId { get; init; }

    public string? CategoryName { get; init; }

    public required string SKU { get; init; }

    public string? Barcode { get; init; }

    public string? Description { get; init; }

    public string? Brand { get; init; }

    public string? Color { get; init; }

    public string? Size { get; init; }

    public string? Dimension { get; init; }

    public decimal CriticalStockLevel { get; init; }

    public decimal UnitPrice { get; init; }

    public decimal VatRate { get; init; }

    public bool IsActive { get; init; }

    public string? ImageUrl { get; init; }

    public string? ImageSource { get; init; }

    public string? ImageFileName { get; init; }

    public string? Note { get; init; }
}
