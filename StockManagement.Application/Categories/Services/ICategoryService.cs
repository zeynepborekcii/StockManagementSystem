using StockManagement.Application.Categories.Dtos;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;

namespace StockManagement.Application.Categories.Services;

public interface ICategoryService
{
    Task<IReadOnlyCollection<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CategoryDto>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult<CategoryDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ServiceResult<CategoryDto>> CreateAsync(CategoryUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<CategoryDto>> UpdateAsync(Guid id, CategoryUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
