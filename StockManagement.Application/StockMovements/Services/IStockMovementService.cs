using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.StockMovements.Dtos;

namespace StockManagement.Application.StockMovements.Services;

public interface IStockMovementService
{
    Task<IReadOnlyCollection<StockMovementDto>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<StockMovementDto>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<StockMovementDto>> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult<StockMovementDto>> StockInAsync(
        StockOperationDto request,
        Guid? userId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<StockMovementDto>> StockOutAsync(
        StockOperationDto request,
        Guid? userId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);
}
