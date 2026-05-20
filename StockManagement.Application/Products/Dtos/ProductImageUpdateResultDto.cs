namespace StockManagement.Application.Products.Dtos;

public sealed class ProductImageUpdateResultDto
{
    public required ProductDto Product { get; init; }

    public string? PreviousImageSource { get; init; }

    public string? PreviousImageFileName { get; init; }
}
