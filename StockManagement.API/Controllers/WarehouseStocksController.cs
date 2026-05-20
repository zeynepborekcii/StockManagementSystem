using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Extensions;
using StockManagement.API.Security;
using StockManagement.Application.WarehouseStocks.Dtos;
using StockManagement.Application.WarehouseStocks.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/warehouse-stocks")]
[Authorize(Policy = "RequireOperationalRole")]
public sealed class WarehouseStocksController : ControllerBase
{
    private readonly IWarehouseStockService _warehouseStockService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public WarehouseStocksController(
        IWarehouseStockService warehouseStockService,
        IOperationalAccessScopeProvider accessScopeProvider)
    {
        _warehouseStockService = warehouseStockService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyCollection<WarehouseStockDto>>> GetAll(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var stocks = await _warehouseStockService.GetAllAsync(scope, cancellationToken);
        return Ok(stocks);
    }

    [HttpGet("critical")]
    public async Task<ActionResult<IReadOnlyCollection<WarehouseStockDto>>> GetCritical(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var stocks = await _warehouseStockService.GetCriticalAsync(scope, cancellationToken);
        return Ok(stocks);
    }

    [HttpGet("{id:guid}")]
    public async Task<ActionResult<WarehouseStockDto>> GetById(Guid id, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var result = await _warehouseStockService.GetByIdAsync(id, scope, cancellationToken);
        return this.ToActionResult(result);
    }

    [HttpGet("warehouse/{warehouseId:guid}")]
    public async Task<ActionResult<IReadOnlyCollection<WarehouseStockDto>>> GetByWarehouse(Guid warehouseId, CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var stocks = await _warehouseStockService.GetByWarehouseIdAsync(warehouseId, scope, cancellationToken);
        return Ok(stocks);
    }
}
