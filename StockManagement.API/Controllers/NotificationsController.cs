using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.Application.Notifications.Dtos;
using StockManagement.Application.Notifications.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/notifications")]
[Authorize(Policy = "RequireOperationalRole")]
public sealed class NotificationsController : ControllerBase
{
    private readonly INotificationService _notificationService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public NotificationsController(
        INotificationService notificationService,
        IOperationalAccessScopeProvider accessScopeProvider)
    {
        _notificationService = notificationService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<NotificationDto>>> GetAll(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var notifications = await _notificationService.GetAllAsync(scope, cancellationToken);
        return Ok(notifications);
    }

    [HttpPatch("{id:guid}/read")]
    public async Task<ActionResult> MarkAsRead(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _notificationService.MarkAsReadAsync(id, scope, cancellationToken);
        return this.ToActionResult(result);
    }
}
