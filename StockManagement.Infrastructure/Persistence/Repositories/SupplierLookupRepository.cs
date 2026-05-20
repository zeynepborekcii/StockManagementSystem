using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class SupplierLookupRepository : ISupplierLookupRepository
{
    private readonly AppDbContext _dbContext;

    public SupplierLookupRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Suppliers.AnyAsync(x => x.Id == id, cancellationToken);
}
