using StockManagement.Domain.Enums;

namespace StockManagement.Application.StockMovements.Dtos;

public sealed class StockMovementDto
{
    public Guid Id { get; init; }

    public Guid ProductId { get; init; }

    public string? ProductName { get; init; }

    public string? ProductSku { get; init; }

    public Guid WarehouseId { get; init; }

    public string? WarehouseName { get; init; }

    public string? WarehouseCode { get; init; }

    public StockMovementType MovementType { get; init; }

    public StockOperationType OperationType { get; init; }

    public decimal Quantity { get; init; }

    public string? Description { get; init; }

    public Guid? CreatedByUserId { get; init; }

    public string? CreatedByEmail { get; init; }

    public Guid? CustomerId { get; init; }

    public string? CustomerName { get; init; }

    public Guid? SupplierId { get; init; }

    public string? SupplierName { get; init; }

    public DateTime TimestampUtc { get; init; }
}
