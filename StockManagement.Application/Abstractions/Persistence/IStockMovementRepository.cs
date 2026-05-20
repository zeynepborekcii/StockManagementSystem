using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Application.Abstractions.Persistence;

public interface IStockMovementRepository
{
    Task<List<StockMovement>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<StockMovement>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<List<StockMovement>> GetByWarehouseIdAsync(Guid warehouseId, CancellationToken cancellationToken = default);

    Task<List<StockMovement>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<StockMovement?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<StockMovement?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task AddAsync(StockMovement stockMovement, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
