using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.Application.Warehouses.Dtos;
using StockManagement.Application.Warehouses.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/warehouses")]
public sealed class WarehousesController : ControllerBase
{
    private readonly IWarehouseService _warehouseService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public WarehousesController(IWarehouseService warehouseService, IOperationalAccessScopeProvider accessScopeProvider)
    {
        _warehouseService = warehouseService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet]
    [Authorize(Policy = "RequireOperationalRole")]
    public async Task<ActionResult<IReadOnlyCollection<WarehouseDto>>> GetAll(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var warehouses = await _warehouseService.GetAllAsync(scope, cancellationToken);
        return Ok(warehouses);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = "RequireOperationalRole")]
    public async Task<ActionResult<WarehouseDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);

        if (!scope.HasGlobalWarehouseAccess && !scope.HasWarehouseAccess(id))
        {
            return NotFound(new { Message = "Warehouse was not found." });
        }

        var result = await _warehouseService.GetByIdAsync(id, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpPost]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<WarehouseDto>> Create(WarehouseUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _warehouseService.CreateAsync(request, cancellationToken);

        if (!result.IsSuccess)
        {
            return this.ToActionResult(result);
        }

        return CreatedAtAction(nameof(GetById), new { id = result.Value!.Id }, result.Value);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult<WarehouseDto>> Update(Guid id, WarehouseUpsertDto request, CancellationToken cancellationToken)
    {
        var result = await _warehouseService.UpdateAsync(id, request, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = "RequireSuperAdminRole")]
    public async Task<ActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await _warehouseService.DeleteAsync(id, cancellationToken);
        return this.ToActionResult(result);
    }
}
