using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Warehouses;

namespace StockManagement.Application.Abstractions.Persistence;

public interface IWarehouseRepository
{
    Task<List<Warehouse>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<Warehouse>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<Warehouse?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<bool> ExistsByNameAsync(string name, Guid? excludedId = null, CancellationToken cancellationToken = default);

    Task<bool> ExistsByCodeAsync(string code, Guid? excludedId = null, CancellationToken cancellationToken = default);

    Task AddAsync(Warehouse warehouse, CancellationToken cancellationToken = default);

    Task DeleteAsync(Warehouse warehouse, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
