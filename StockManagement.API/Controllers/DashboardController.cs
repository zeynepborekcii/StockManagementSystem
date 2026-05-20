using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using StockManagement.API.Security;
using StockManagement.Application.Dashboard.Dtos;
using StockManagement.Application.Dashboard.Services;

namespace StockManagement.API.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize(Policy = "RequireOperationalRole")]
public sealed class DashboardController : ControllerBase
{
    private readonly IDashboardService _dashboardService;
    private readonly IOperationalAccessScopeProvider _accessScopeProvider;

    public DashboardController(IDashboardService dashboardService, IOperationalAccessScopeProvider accessScopeProvider)
    {
        _dashboardService = dashboardService;
        _accessScopeProvider = accessScopeProvider;
    }

    [HttpGet("summary")]
    public async Task<ActionResult<DashboardSummaryDto>> GetSummary(CancellationToken cancellationToken)
    {
        var scope = await _accessScopeProvider.ResolveAsync(User, cancellationToken);
        var summary = await _dashboardService.GetSummaryAsync(scope, cancellationToken);
        return Ok(summary);
    }
}
