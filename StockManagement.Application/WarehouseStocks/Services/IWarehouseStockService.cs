using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.WarehouseStocks.Dtos;

namespace StockManagement.Application.WarehouseStocks.Services;

public interface IWarehouseStockService
{
    Task<IReadOnlyCollection<WarehouseStockDto>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WarehouseStockDto>> GetCriticalAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<WarehouseStockDto>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<WarehouseStockDto>> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);
}
