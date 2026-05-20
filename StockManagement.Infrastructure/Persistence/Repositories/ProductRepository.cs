using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Products;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class ProductRepository : IProductRepository
{
    private readonly AppDbContext _dbContext;

    public ProductRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Product>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<List<Product>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default)
    {
        if (scope.HasGlobalWarehouseAccess)
        {
            return GetAllAsync(cancellationToken);
        }

        return _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .Where(product => _dbContext.WarehouseStocks.Any(
                stock => stock.ProductId == product.Id && scope.WarehouseIds.Contains(stock.WarehouseId)))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Product?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .Include(x => x.Category)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Product?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default)
    {
        if (scope.HasGlobalWarehouseAccess)
        {
            return GetByIdAsync(id, cancellationToken);
        }

        return _dbContext.Products
            .AsNoTracking()
            .Include(x => x.Category)
            .FirstOrDefaultAsync(
                product => product.Id == id && _dbContext.WarehouseStocks.Any(
                    stock => stock.ProductId == product.Id && scope.WarehouseIds.Contains(stock.WarehouseId)),
                cancellationToken);
    }

    public Task<bool> ExistsBySkuAsync(string sku, Guid? excludedId = null, CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .AnyAsync(
                x => x.SKU == sku && (!excludedId.HasValue || x.Id != excludedId.Value),
                cancellationToken);

    public Task<bool> ExistsByBarcodeAsync(string barcode, Guid? excludedId = null, CancellationToken cancellationToken = default) =>
        _dbContext.Products
            .AnyAsync(
                x => x.Barcode == barcode && (!excludedId.HasValue || x.Id != excludedId.Value),
                cancellationToken);

    public Task AddAsync(Product product, CancellationToken cancellationToken = default) =>
        _dbContext.Products.AddAsync(product, cancellationToken).AsTask();

    public Task DeleteAsync(Product product, CancellationToken cancellationToken = default)
    {
        _dbContext.Products.Remove(product);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
