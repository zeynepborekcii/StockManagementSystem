using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Products;

namespace StockManagement.Application.Abstractions.Persistence;

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<Product>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Product?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<bool> ExistsBySkuAsync(string sku, Guid? excludedId = null, CancellationToken cancellationToken = default);

    Task<bool> ExistsByBarcodeAsync(string barcode, Guid? excludedId = null, CancellationToken cancellationToken = default);

    Task AddAsync(Product product, CancellationToken cancellationToken = default);

    Task DeleteAsync(Product product, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
