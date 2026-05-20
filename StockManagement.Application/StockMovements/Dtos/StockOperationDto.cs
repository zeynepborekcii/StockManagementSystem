using StockManagement.Domain.Enums;

namespace StockManagement.Application.StockMovements.Dtos;

public sealed class StockOperationDto
{
    public Guid ProductId { get; set; }

    public Guid WarehouseId { get; set; }

    public decimal Quantity { get; set; }

    public string? Description { get; set; }

    public Guid? ReplenishmentRequestId { get; set; }

    public StockOperationType OperationType { get; set; } = StockOperationType.Other;

    public Guid? CustomerId { get; set; }

    public Guid? SupplierId { get; set; }

    public IReadOnlyCollection<StockOperationLineDto> Lines { get; set; } = [];
}

public sealed class StockOperationLineDto
{
    public Guid WarehouseId { get; set; }

    public Guid ProductId { get; set; }

    public decimal Quantity { get; set; }
}
