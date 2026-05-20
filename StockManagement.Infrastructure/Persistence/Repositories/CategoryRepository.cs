using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Categories;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class CategoryRepository : ICategoryRepository
{
    private readonly AppDbContext _dbContext;

    public CategoryRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Category>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Categories
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<List<Category>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default)
    {
        if (scope.HasGlobalWarehouseAccess)
        {
            return GetAllAsync(cancellationToken);
        }

        return _dbContext.Categories
            .AsNoTracking()
            .Where(category => _dbContext.Products.Any(
                product => product.CategoryId == category.Id &&
                           _dbContext.WarehouseStocks.Any(
                               stock => stock.ProductId == product.Id && scope.WarehouseIds.Contains(stock.WarehouseId))))
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);
    }

    public Task<Category?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Categories
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? excludedId = null, CancellationToken cancellationToken = default) =>
        _dbContext.Categories
            .AnyAsync(
                x => x.Name == name && (!excludedId.HasValue || x.Id != excludedId.Value),
                cancellationToken);

    public Task AddAsync(Category category, CancellationToken cancellationToken = default) =>
        _dbContext.Categories.AddAsync(category, cancellationToken).AsTask();

    public Task DeleteAsync(Category category, CancellationToken cancellationToken = default)
    {
        _dbContext.Categories.Remove(category);
        return Task.CompletedTask;
    }

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
