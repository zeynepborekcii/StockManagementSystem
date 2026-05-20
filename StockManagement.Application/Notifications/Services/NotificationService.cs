using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;
using StockManagement.Application.Notifications.Dtos;
using StockManagement.Domain.Entities.Notifications;

namespace StockManagement.Application.Notifications.Services;

public sealed class NotificationService : INotificationService
{
    private readonly INotificationRepository _notificationRepository;

    public NotificationService(INotificationRepository notificationRepository)
    {
        _notificationRepository = notificationRepository;
    }

    public async Task<IReadOnlyCollection<NotificationDto>> GetAllAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var notifications = await _notificationRepository.GetAllAsync(scope, cancellationToken);
        return notifications.Select(Map).ToArray();
    }

    public async Task<IReadOnlyCollection<NotificationDto>> GetRecentAsync(
        int count,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var notifications = await _notificationRepository.GetRecentAsync(count, scope, cancellationToken);
        return notifications.Select(Map).ToArray();
    }

    public async Task<ServiceResult> MarkAsReadAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var notification = await _notificationRepository.GetByIdAsync(id, scope, cancellationToken);

        if (notification is null)
        {
            return ServiceResult.Failure(new ServiceError
            {
                Type = ErrorType.NotFound,
                Message = "Notification was not found."
            });
        }

        if (!notification.IsRead)
        {
            notification.IsRead = true;
            notification.ReadOnUtc = DateTime.UtcNow;
            notification.ModifiedOnUtc = DateTime.UtcNow;
            await _notificationRepository.SaveChangesAsync(cancellationToken);
        }

        return ServiceResult.Success();
    }

    private static NotificationDto Map(Notification notification) => new()
    {
        Id = notification.Id,
        ProductId = notification.ProductId,
        ProductName = notification.Product?.Name,
        WarehouseId = notification.WarehouseId,
        WarehouseName = notification.Warehouse?.Name,
        Type = notification.Type,
        Title = notification.Title,
        Message = notification.Message,
        RedirectUrl = notification.RedirectUrl,
        IsRead = notification.IsRead,
        CreatedOnUtc = AsUtc(notification.CreatedOnUtc)
    };

    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
