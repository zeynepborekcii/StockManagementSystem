using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class DashboardRepository : IDashboardRepository
{
    private readonly AppDbContext _dbContext;

    public DashboardRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> GetTotalProductsAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default)
    {
        if (scope.HasGlobalWarehouseAccess)
        {
            return _dbContext.Products.CountAsync(cancellationToken);
        }

        return _dbContext.WarehouseStocks
            .AsNoTracking()
            .Where(stock => scope.WarehouseIds.Contains(stock.WarehouseId))
            .Select(stock => stock.ProductId)
            .Distinct()
            .CountAsync(cancellationToken);
    }

    public Task<int> GetTotalWarehousesAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default)
    {
        if (scope.HasGlobalWarehouseAccess)
        {
            return _dbContext.Warehouses.CountAsync(cancellationToken);
        }

        return _dbContext.Warehouses
            .AsNoTracking()
            .Where(warehouse => scope.WarehouseIds.Contains(warehouse.Id))
            .CountAsync(cancellationToken);
    }
}
