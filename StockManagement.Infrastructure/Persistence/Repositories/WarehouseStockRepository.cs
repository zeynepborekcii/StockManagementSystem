using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class WarehouseStockRepository : IWarehouseStockRepository
{
    private readonly AppDbContext _dbContext;

    public WarehouseStockRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<WarehouseStock>> GetAllAsync(CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .OrderBy(x => x.Warehouse!.Name)
            .ThenBy(x => x.Product!.Name)
            .ToListAsync(cancellationToken);

    public Task<List<WarehouseStock>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .OrderBy(x => x.Warehouse!.Name)
            .ThenBy(x => x.Product!.Name)
            .ToListAsync(cancellationToken);

    public Task<List<WarehouseStock>> GetByWarehouseIdAsync(Guid warehouseId, CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .Where(x => x.WarehouseId == warehouseId)
            .OrderBy(x => x.Product!.Name)
            .ToListAsync(cancellationToken);

    public Task<List<WarehouseStock>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .Where(x => x.WarehouseId == warehouseId)
            .OrderBy(x => x.Product!.Name)
            .ToListAsync(cancellationToken);

    public Task<WarehouseStock?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<WarehouseStock?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<WarehouseStock?> GetByProductAndWarehouseAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default) =>
        _dbContext.WarehouseStocks
            .Include(x => x.Product)
            .Include(x => x.Warehouse)
            .FirstOrDefaultAsync(
                x => x.ProductId == productId && x.WarehouseId == warehouseId,
                cancellationToken);

    public Task AddAsync(WarehouseStock warehouseStock, CancellationToken cancellationToken = default) =>
        _dbContext.WarehouseStocks.AddAsync(warehouseStock, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<WarehouseStock> BuildQueryable() =>
        _dbContext.WarehouseStocks
            .AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.Warehouse);

    private IQueryable<WarehouseStock> BuildQueryable(OperationalAccessScope scope)
    {
        var query = BuildQueryable();

        return scope.HasGlobalWarehouseAccess
            ? query
            : query.Where(x => scope.WarehouseIds.Contains(x.WarehouseId));
    }
}
