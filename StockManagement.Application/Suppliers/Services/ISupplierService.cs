using StockManagement.Application.Common.Results;
using StockManagement.Application.Suppliers.Dtos;

namespace StockManagement.Application.Suppliers.Services;

public interface ISupplierService
{
    Task<IReadOnlyCollection<SupplierDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<SupplierDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<SupplierDto>> CreateAsync(SupplierUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<SupplierDto>> UpdateAsync(Guid id, SupplierUpsertDto request, CancellationToken cancellationToken = default);
}
