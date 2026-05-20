using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Application.Abstractions.Persistence;

public interface IWarehouseStockRepository
{
    Task<List<WarehouseStock>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<WarehouseStock>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<List<WarehouseStock>> GetByWarehouseIdAsync(Guid warehouseId, CancellationToken cancellationToken = default);

    Task<List<WarehouseStock>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<WarehouseStock?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<WarehouseStock?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<WarehouseStock?> GetByProductAndWarehouseAsync(Guid productId, Guid warehouseId, CancellationToken cancellationToken = default);

    Task AddAsync(WarehouseStock warehouseStock, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
