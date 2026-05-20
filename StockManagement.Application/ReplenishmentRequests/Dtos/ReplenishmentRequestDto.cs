using StockManagement.Domain.Enums;

namespace StockManagement.Application.ReplenishmentRequests.Dtos;

public sealed class ReplenishmentRequestDto
{
    public Guid Id { get; init; }

    public ReplenishmentRequestType Type { get; init; }

    public Guid ProductId { get; init; }

    public string? ProductName { get; init; }

    public string? ProductSku { get; init; }

    public Guid TargetWarehouseId { get; init; }

    public string? TargetWarehouseName { get; init; }

    public Guid? SourceWarehouseId { get; init; }

    public string? SourceWarehouseName { get; init; }

    public Guid? SupplierId { get; init; }

    public string? SupplierName { get; init; }

    public decimal RequestedQuantity { get; init; }

    public ReplenishmentRequestStatus Status { get; init; }

    public string? Note { get; init; }

    public Guid? RequestedByUserId { get; init; }

    public string? RequestedByEmail { get; init; }

    public DateTime RequestedOnUtc { get; init; }

    public Guid? ApprovedByUserId { get; init; }

    public string? ApprovedByEmail { get; init; }

    public DateTime? ApprovedOnUtc { get; init; }
}
