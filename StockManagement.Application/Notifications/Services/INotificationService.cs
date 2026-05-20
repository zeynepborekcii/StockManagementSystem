using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Notifications.Dtos;

namespace StockManagement.Application.Notifications.Services;

public interface INotificationService
{
    Task<IReadOnlyCollection<NotificationDto>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<NotificationDto>> GetRecentAsync(int count, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult> MarkAsReadAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);
}
