using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Domain.Entities.Suppliers;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class SupplierRepository : ISupplierRepository
{
    private readonly AppDbContext _dbContext;

    public SupplierRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Supplier>> GetAllAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Suppliers
            .AsNoTracking()
            .OrderBy(x => x.Name)
            .ToListAsync(cancellationToken);

    public Task<Supplier?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Suppliers.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<bool> ExistsByNameAsync(string name, Guid? excludedId = null, CancellationToken cancellationToken = default) =>
        _dbContext.Suppliers.AnyAsync(
            x => x.Name == name && (!excludedId.HasValue || x.Id != excludedId.Value),
            cancellationToken);

    public Task AddAsync(Supplier supplier, CancellationToken cancellationToken = default) =>
        _dbContext.Suppliers.AddAsync(supplier, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);
}
