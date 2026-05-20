namespace StockManagement.Application.ReplenishmentRequests.Dtos;

public sealed class CreateTransferRequestDto
{
    public Guid ProductId { get; set; }

    public Guid TargetWarehouseId { get; set; }

    public Guid SourceWarehouseId { get; set; }

    public decimal RequestedQuantity { get; set; }

    public string? Note { get; set; }
}
