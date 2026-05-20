using StockManagement.Domain.Enums;

namespace StockManagement.Application.Notifications.Dtos;

public sealed class NotificationDto
{
    public Guid Id { get; init; }

    public Guid? ProductId { get; init; }

    public string? ProductName { get; init; }

    public Guid? WarehouseId { get; init; }

    public string? WarehouseName { get; init; }

    public NotificationType Type { get; init; }

    public required string Title { get; init; }

    public required string Message { get; init; }

    public string? RedirectUrl { get; init; }

    public bool IsRead { get; init; }

    public DateTime CreatedOnUtc { get; init; }
}
