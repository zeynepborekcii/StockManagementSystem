using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Application.Dashboard.Dtos;
using StockManagement.Application.Notifications.Services;
using StockManagement.Application.StockMovements.Services;
using StockManagement.Application.WarehouseStocks.Services;

namespace StockManagement.Application.Dashboard.Services;

public sealed class DashboardService : IDashboardService
{
    private readonly IDashboardRepository _dashboardRepository;
    private readonly IWarehouseStockService _warehouseStockService;
    private readonly IStockMovementService _stockMovementService;
    private readonly INotificationService _notificationService;

    public DashboardService(
        IDashboardRepository dashboardRepository,
        IWarehouseStockService warehouseStockService,
        IStockMovementService stockMovementService,
        INotificationService notificationService)
    {
        _dashboardRepository = dashboardRepository;
        _warehouseStockService = warehouseStockService;
        _stockMovementService = stockMovementService;
        _notificationService = notificationService;
    }

    public async Task<DashboardSummaryDto> GetSummaryAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var totalProducts = await _dashboardRepository.GetTotalProductsAsync(scope, cancellationToken);
        var totalWarehouses = await _dashboardRepository.GetTotalWarehousesAsync(scope, cancellationToken);
        var criticalStocks = await _warehouseStockService.GetCriticalAsync(scope, cancellationToken);
        var recentStockMovements = await _stockMovementService.GetAllAsync(scope, cancellationToken);
        var recentNotifications = await _notificationService.GetRecentAsync(10, scope, cancellationToken);

        return new DashboardSummaryDto
        {
            TotalProducts = totalProducts,
            TotalWarehouses = totalWarehouses,
            CriticalStockCount = criticalStocks.Count,
            RecentStockMovements = recentStockMovements.Take(10).ToArray(),
            RecentNotifications = recentNotifications
        };
    }
}
