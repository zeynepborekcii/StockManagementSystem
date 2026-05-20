namespace StockManagement.Application.ReplenishmentRequests.Dtos;

public sealed class CreatePurchaseRequestDto
{
    public Guid ProductId { get; set; }

    public Guid TargetWarehouseId { get; set; }

    public Guid? SupplierId { get; set; }

    public decimal RequestedQuantity { get; set; }

    public string? Note { get; set; }
}
