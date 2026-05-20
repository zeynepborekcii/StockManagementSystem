using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Warehouses.Dtos;

namespace StockManagement.Application.Warehouses.Services;

public interface IWarehouseService
{
    Task<IReadOnlyCollection<WarehouseDto>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult<WarehouseDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<WarehouseDto>> CreateAsync(WarehouseUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<WarehouseDto>> UpdateAsync(Guid id, WarehouseUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
