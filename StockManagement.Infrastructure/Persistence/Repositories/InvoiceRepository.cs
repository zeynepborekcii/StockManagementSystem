using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Enums;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class InvoiceRepository : IInvoiceRepository
{
    private readonly AppDbContext _dbContext;

    public InvoiceRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Invoice>> GetByTypeAsync(
        InvoiceType type,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .Where(x => x.Type == type)
            .OrderByDescending(x => x.InvoiceDate)
            .ThenByDescending(x => x.InvoiceNumber)
            .ToListAsync(cancellationToken);

    public Task<Invoice?> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<string?> GetLatestInvoiceNumberAsync(
        InvoiceType type,
        int year,
        CancellationToken cancellationToken = default)
    {
        var prefix = GetPrefix(type, year);

        return _dbContext.Invoices
            .AsNoTracking()
            .Where(x => x.Type == type && x.InvoiceNumber.StartsWith(prefix))
            .OrderByDescending(x => x.InvoiceNumber)
            .Select(x => x.InvoiceNumber)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default) =>
        _dbContext.Invoices.AddAsync(invoice, cancellationToken).AsTask();

    private static string GetPrefix(InvoiceType type, int year) =>
        $"{(type == InvoiceType.Sales ? "SAT" : "ALS")}-{year}-";

    private IQueryable<Invoice> BuildQueryable(OperationalAccessScope scope)
    {
        var query = _dbContext.Invoices
            .AsNoTracking()
            .Include(x => x.Customer)
            .Include(x => x.Supplier)
            .Include(x => x.Warehouse)
            .Include(x => x.CreatedByUser)
            .Include(x => x.Lines)
                .ThenInclude(x => x.Product)
            .AsSplitQuery();

        return scope.HasGlobalWarehouseAccess
            ? query
            : query.Where(x => scope.WarehouseIds.Contains(x.WarehouseId));
    }
}
