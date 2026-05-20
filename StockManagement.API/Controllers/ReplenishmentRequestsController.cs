using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.Application.ReplenishmentRequests.Dtos;
using StockManagement.Application.ReplenishmentRequests.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/replenishment-requests")]
[Authorize(Policy = "RequireOperationalRole")]
public sealed class ReplenishmentRequestsController : ControllerBase
{
    private readonly IReplenishmentRequestService _replenishmentRequestService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public ReplenishmentRequestsController(
        IReplenishmentRequestService replenishmentRequestService,
        IOperationalAccessScopeProvider accessScopeProvider)
    {
        _replenishmentRequestService = replenishmentRequestService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<ReplenishmentRequestDto>>> GetAll(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var requests = await _replenishmentRequestService.GetAllAsync(scope, cancellationToken);
        return Ok(requests);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<ReplenishmentRequestDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _replenishmentRequestService.GetByIdAsync(id, scope, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost("transfer")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult> Transfer(
        CreateTransferRequestDto request,
        CancellationToken cancellationToken)
    {
        var result = await _replenishmentRequestService.ExecuteDirectTransferAsync(
            request,
            GetCurrentUserId(),
            cancellationToken);

        return this.ToActionResult(result);
    }

    [HttpPost("purchase")]
    public async Task<ActionResult<ReplenishmentRequestDto>> CreatePurchase(
        CreatePurchaseRequestDto request,
        CancellationToken cancellationToken)
    {
        if (User.IsInRole(StockManagement.Domain.Constants.RoleNames.SuperAdmin))
        {
            return BadRequest(new
            {
                Errors = new[]
                {
                    new
                    {
                        Field = "Role",
                        Message = "SuperAdmin should use direct transfer or approve purchase requests instead of creating purchase requests."
                    }
                }
            });
        }

        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _replenishmentRequestService.CreatePurchaseRequestAsync(
            request,
            GetCurrentUserId(),
            scope,
            cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPatch("{id:guid}/approve")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<ReplenishmentRequestDto>> Approve(Guid id, CancellationToken cancellationToken)
    {
        var result = await _replenishmentRequestService.ApproveAsync(id, GetCurrentUserId(), cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPatch("{id:guid}/reject")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<ReplenishmentRequestDto>> Reject(Guid id, CancellationToken cancellationToken)
    {
        var result = await _replenishmentRequestService.RejectAsync(id, GetCurrentUserId(), cancellationToken);
        return this.ToActionResult(result);
    }

    private Guid? GetCurrentUserId()
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(rawUserId, out var userId) ? userId : null;
    }
}
