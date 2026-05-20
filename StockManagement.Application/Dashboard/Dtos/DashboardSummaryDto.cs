using StockManagement.Application.Notifications.Dtos;
using StockManagement.Application.StockMovements.Dtos;

namespace StockManagement.Application.Dashboard.Dtos;

public sealed class DashboardSummaryDto
{
    public int TotalProducts { get; init; }

    public int TotalWarehouses { get; init; }

    public int CriticalStockCount { get; init; }

    public required IReadOnlyCollection<StockMovementDto> RecentStockMovements { get; init; }

    public required IReadOnlyCollection<NotificationDto> RecentNotifications { get; init; }
}
