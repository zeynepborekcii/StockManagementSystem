using StockManagement.Application.Common.Results;
using StockManagement.Application.Customers.Dtos;

namespace StockManagement.Application.Customers.Services;

public interface ICustomerService
{
    Task<IReadOnlyCollection<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<ServiceResult<CustomerDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<CustomerDto>> CreateAsync(CustomerUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<CustomerDto>> UpdateAsync(Guid id, CustomerUpsertDto request, CancellationToken cancellationToken = default);
}
