using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Warehouses;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class WarehouseRepository : IWarehouseRepository
{
    private readonly AppDbContext _dbContext;

    public WarehouseRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Warehouse>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Warehouses
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<List<Warehouse>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default)
    {
        if (scope.HasGlobalWarehouseAccess)
        {
            return GetAllAsync(cancellationToken);
        }

        return _dbContext.Warehouses
            .AsNoTracking()
            .Where(x => scope.WarehouseIds.Contains(x.Id))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Warehouse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Warehouses
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? excludedId = null, CancellationToken cancellationToken = default) =>
        _dbContext.Warehouses
            .AnyAsync(
                x => x.Name == name && (!excludedId.HasValue || x.Id != excludedId.Value),
                cancellationToken);

    public Task<bool> ExistsByCodeAsync(string code, Guid? excludedId = null, CancellationToken cancellationToken = default) =>
        _dbContext.Warehouses
            .AnyAsync(
                x => x.Code == code && (!excludedId.HasValue || x.Id != excludedId.Value),
                cancellationToken);

    public Task AddAsync(Warehouse warehouse, CancellationToken cancellationToken = default) =>
        _dbContext.Warehouses.AddAsync(warehouse, cancellationToken).AsTask();

    public Task DeleteAsync(Warehouse warehouse, CancellationToken cancellationToken = default)
    {
        _dbContext.Warehouses.Remove(warehouse);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
