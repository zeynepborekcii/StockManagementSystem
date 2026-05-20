using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Products.Dtos;

namespace StockManagement.Application.Products.Services;

public interface IProductService
{
    Task<IReadOnlyCollection<ProductDto>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult<ProductDto>> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult<ProductDto>> CreateAsync(ProductUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<ProductDto>> UpdateAsync(Guid id, ProductUpsertDto request, CancellationToken cancellationToken = default);

    Task<ServiceResult<ProductImageUpdateResultDto>> UpdateImageAsync(
        Guid id,
        string imageUrl,
        string imageSource,
        string imageFileName,
        CancellationToken cancellationToken = default);

    Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default);
}
