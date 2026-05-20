using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class StockMovementRepository : IStockMovementRepository
{
    private readonly AppDbContext _dbContext;

    public StockMovementRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<StockMovement>> GetAllAsync(CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .OrderByDescending(x => x.OccurredOnUtc)
            .ToListAsync(cancellationToken);

    public Task<List<StockMovement>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .OrderByDescending(x => x.OccurredOnUtc)
            .ToListAsync(cancellationToken);

    public Task<List<StockMovement>> GetByWarehouseIdAsync(Guid warehouseId, CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .Where(x => x.WarehouseId == warehouseId)
            .OrderByDescending(x => x.OccurredOnUtc)
            .ToListAsync(cancellationToken);

    public Task<List<StockMovement>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .Where(x => x.WarehouseId == warehouseId)
            .OrderByDescending(x => x.OccurredOnUtc)
            .ToListAsync(cancellationToken);

    public Task<StockMovement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<StockMovement?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task AddAsync(StockMovement stockMovement, CancellationToken cancellationToken = default) =>
        _dbContext.StockMovements.AddAsync(stockMovement, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<StockMovement> BuildQueryable() =>
        _dbContext.StockMovements
            .AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.Warehouse)
            .Include(x => x.Customer)
            .Include(x => x.Supplier)
            .Include(x => x.PerformedByUser);

    private IQueryable<StockMovement> BuildQueryable(OperationalAccessScope scope)
    {
        var query = BuildQueryable();

        return scope.HasGlobalWarehouseAccess
            ? query
            : query.Where(x => scope.WarehouseIds.Contains(x.WarehouseId));
    }
}
