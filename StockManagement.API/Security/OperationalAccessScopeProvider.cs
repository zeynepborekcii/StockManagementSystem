using System.Security.Claims;
using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Constants;
using StockManagement.Infrastructure.Persistence;

namespace StockManagement.API.Security;

public sealed class OperationalAccessScopeProvider : IOperationalAccessScopeProvider
{
    private readonly AppDbContext _dbContext;

    public OperationalAccessScopeProvider(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<OperationalAccessScope> ResolveAsync(
        ClaimsPrincipal principal,
        CancellationToken cancellationToken = default)
    {
        var rawUserId = principal.FindFirstValue(ClaimTypes.NameIdentifier);
        var userId = Guid.TryParse(rawUserId, out var parsedUserId) ? parsedUserId : (Guid?)null;

        if (principal.IsInRole(RoleNames.SuperAdmin))
        {
            return OperationalAccessScope.Global(userId);
        }

        if (!userId.HasValue)
        {
            return OperationalAccessScope.Limited(userId, []);
        }

        var warehouseIds = await _dbContext.UserWarehouseMappings
            .AsNoTracking()
            .Where(mapping =>
                mapping.UserId == userId.Value &&
                mapping.IsActive &&
                mapping.Warehouse != null &&
                mapping.Warehouse.IsActive)
            .Select(mapping => mapping.WarehouseId)
            .Distinct()
            .ToListAsync(cancellationToken);

        return OperationalAccessScope.Limited(userId, warehouseIds);
    }
}
