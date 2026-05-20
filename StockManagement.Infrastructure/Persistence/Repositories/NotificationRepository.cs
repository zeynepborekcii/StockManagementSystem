using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Notifications;
using StockManagement.Domain.Enums;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class NotificationRepository : INotificationRepository
{
    private readonly AppDbContext _dbContext;

    public NotificationRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<List<Notification>> GetAllAsync(CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .OrderByDescending(x => x.CreatedOnUtc)
            .ToListAsync(cancellationToken);

    public Task<List<Notification>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .OrderByDescending(x => x.CreatedOnUtc)
            .ToListAsync(cancellationToken);

    public Task<List<Notification>> GetRecentAsync(int count, CancellationToken cancellationToken = default) =>
        BuildQueryable()
            .OrderByDescending(x => x.CreatedOnUtc)
            .Take(count)
            .ToListAsync(cancellationToken);

    public Task<List<Notification>> GetRecentAsync(
        int count,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        BuildQueryable(scope)
            .OrderByDescending(x => x.CreatedOnUtc)
            .Take(count)
            .ToListAsync(cancellationToken);

    public Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications.FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Notification?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default) =>
        BuildTrackedQueryable(scope)
            .FirstOrDefaultAsync(x => x.Id == id, cancellationToken);

    public Task<Notification?> GetLatestByWarehouseAndProductAsync(
        Guid warehouseId,
        Guid productId,
        NotificationType type,
        CancellationToken cancellationToken = default) =>
        _dbContext.Notifications
            .OrderByDescending(x => x.CreatedOnUtc)
            .FirstOrDefaultAsync(
                x => x.WarehouseId == warehouseId &&
                     x.ProductId == productId &&
                     x.Type == type,
                cancellationToken);

    public Task AddAsync(Notification notification, CancellationToken cancellationToken = default) =>
        _dbContext.Notifications.AddAsync(notification, cancellationToken).AsTask();

    public Task SaveChangesAsync(CancellationToken cancellationToken = default) =>
        _dbContext.SaveChangesAsync(cancellationToken);

    private IQueryable<Notification> BuildQueryable() =>
        _dbContext.Notifications
            .AsNoTracking()
            .Include(x => x.Product)
            .Include(x => x.Warehouse);

    private IQueryable<Notification> BuildQueryable(OperationalAccessScope scope)
    {
        var query = BuildQueryable();

        if (scope.UserId.HasValue)
        {
            query = query.Where(x => !x.UserId.HasValue || x.UserId == scope.UserId.Value);
        }

        return scope.HasGlobalWarehouseAccess
            ? query
            : query.Where(x => !x.WarehouseId.HasValue || scope.WarehouseIds.Contains(x.WarehouseId.Value));
    }

    private IQueryable<Notification> BuildTrackedQueryable(OperationalAccessScope scope)
    {
        IQueryable<Notification> query = _dbContext.Notifications;

        if (scope.UserId.HasValue)
        {
            query = query.Where(x => !x.UserId.HasValue || x.UserId == scope.UserId.Value);
        }

        return scope.HasGlobalWarehouseAccess
            ? query
            : query.Where(x => !x.WarehouseId.HasValue || scope.WarehouseIds.Contains(x.WarehouseId.Value));
    }
}
