using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.ReplenishmentRequests;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class ReplenishmentRequestRepository : IReplenishmentRequestRepository
{
    private readonly AppDbContext _dbContext;

    public ReplenishmentRequestRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<ReplenishmentRequest>> GetAllAsync(CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .OrderByDescending(x => x.RequestedOnUtc)
            .ToListAsync(cancellationToken);

    public Task<List<ReplenishmentRequest>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .OrderByDescending(x => x.RequestedOnUtc)
            .ToListAsync(cancellationToken);

    public Task<ReplenishmentRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<ReplenishmentRequest?> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<ReplenishmentRequest?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.ReplenishmentRequests
            .Include(x => x.Product)
            .Include(x => x.TargetWarehouse)
            .Include(x => x.SourceWarehouse)
            .Include(x => x.Supplier)
            .Include(x => x.RequestedByUser)
            .Include(x => x.ApprovedByUser)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<ReplenishmentRequest?> GetOldestApprovedPurchaseRequestAsync(
        Guid productId,
        Guid targetWarehouseId,
        CancellationToken cancellationToken = default) =>
        _dbContext.ReplenishmentRequests
            .Include(x => x.Product)
            .Include(x => x.TargetWarehouse)
            .Include(x => x.RequestedByUser)
            .Where(x =>
                x.Type == Domain.Enums.ReplenishmentRequestType.Purchase &&
                x.Status == Domain.Enums.ReplenishmentRequestStatus.Approved &&
                x.ProductId == productId &&
                x.TargetWarehouseId == targetWarehouseId)
            .OrderBy(x => x.RequestedOnUtc)
            .FirstOrDefaultAsync(cancellationToken);

    public Task AddAsync(ReplenishmentRequest request, CancellationToken cancellationToken = default) =>
        _dbContext.ReplenishmentRequests.AddAsync(request, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<ReplenishmentRequest> BuildQueryable() =>
        _dbContext.ReplenishmentRequests
            .AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.TargetWarehouse)
            .Include(x => x.SourceWarehouse)
            .Include(x => x.Supplier)
            .Include(x => x.RequestedByUser)
            .Include(x => x.ApprovedByUser);

    private IQueryable<ReplenishmentRequest> BuildQueryable(OperationalAccessScope scope)
    {
        var query = BuildQueryable();

        return scope.HasGlobalWarehouseAccess
            ? query
            : query.Where(x =>
                scope.WarehouseIds.Contains(x.TargetWarehouseId) ||
                (x.SourceWarehouseId.HasValue && scope.WarehouseIds.Contains(x.SourceWarehouseId.Value)));
    }
}
