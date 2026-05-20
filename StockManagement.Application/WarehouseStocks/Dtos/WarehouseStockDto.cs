namespace StockManagement.Application.WarehouseStocks.Dtos;

public sealed class WarehouseStockDto
{
    public Guid Id { get; init; }

    public Guid ProductId { get; init; }

    public string? ProductName { get; init; }

    public string? ProductSku { get; init; }

    public Guid WarehouseId { get; init; }

    public string? WarehouseName { get; init; }

    public string? WarehouseCode { get; init; }

    public decimal QuantityOnHand { get; init; }

    public decimal QuantityReserved { get; init; }

    public decimal AvailableQuantity { get; init; }

    public DateTime? LastCountedOnUtc { get; init; }
}
