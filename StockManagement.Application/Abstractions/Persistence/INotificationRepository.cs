using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Notifications;
using StockManagement.Domain.Enums;

namespace StockManagement.Application.Abstractions.Persistence;

public interface INotificationRepository
{
    Task<List<Notification>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<Notification>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<List<Notification>> GetRecentAsync(int count, CancellationToken cancellationToken = default);

    Task<List<Notification>> GetRecentAsync(int count, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<Notification?> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<Notification?> GetLatestByWarehouseAndProductAsync(
        Guid warehouseId,
        Guid productId,
        NotificationType type,
        CancellationToken cancellationToken = default);

    Task AddAsync(Notification notification, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
