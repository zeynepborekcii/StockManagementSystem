using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.Application.StockMovements.Dtos;
using StockManagement.Application.StockMovements.Services;
using StockManagement.Domain.Enums;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/stock-movements")]
[Authorize(Policy = "RequireOperationalRole")]
public sealed class StockMovementsController : ControllerBase
{
    private readonly IStockMovementService _stockMovementService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public StockMovementsController(
        IStockMovementService stockMovementService,
        IOperationalAccessScopeProvider accessScopeProvider)
    {
        _stockMovementService = stockMovementService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<StockMovementDto>>> GetAll(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var movements = await _stockMovementService.GetAllAsync(scope, cancellationToken);
        return Ok(movements);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<StockMovementDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _stockMovementService.GetByIdAsync(id, scope, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("warehouse/{warehouseId:guid}")]
    public async Task<ActionResult<IReadOnlyCollection<StockMovementDto>>> GetByWarehouse(Guid warehouseId, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var movements = await _stockMovementService.GetByWarehouseIdAsync(warehouseId, scope, cancellationToken);
        return Ok(movements);
    }

    [HttpPost("stock-in")]
    public async Task<ActionResult<StockMovementDto>> StockIn(StockOperationDto request, CancellationToken cancellationToken)
    {
        request.OperationType = StockOperationType.Purchase;
        request.CustomerId = null;

        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _stockMovementService.StockInAsync(request, GetCurrentUserId(), scope, cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPost("stock-out")]
    public async Task<ActionResult<StockMovementDto>> StockOut(StockOperationDto request, CancellationToken cancellationToken)
    {
        request.OperationType = StockOperationType.Sales;
        request.SupplierId = null;

        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _stockMovementService.StockOutAsync(request, GetCurrentUserId(), scope, cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    private Guid? GetCurrentUserId()
    {
        var rawUserId = User.FindFirstValue(ClaimTypes.NameIdentifier);

        return Guid.TryParse(rawUserId, out var userId) ? userId : null;
    }
}
