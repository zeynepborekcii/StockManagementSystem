using Microsoft.EntityFrameworkCore;
using StockManagement.Application.Abstractions.Persistence;

namespace StockManagement.Infrastructure.Persistence.Repositories;

public sealed class UserLookupRepository : IUserLookupRepository
{
    private readonly AppDbContext _dbContext;

    public UserLookupRepository(AppDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default) =>
        _dbContext.Users.AnyAsync(x => x.Id == id, cancellationToken);

    public async Task<IReadOnlyCollection<string>> GetRolesAsync(Guid id, CancellationToken cancellationToken = default) =>
        await _dbContext.UserRoles
            .AsNoTracking()
            .Where(userRole => userRole.UserId == id)
            .Join(
                _dbContext.Roles.AsNoTracking(),
                userRole => userRole.RoleId,
                role => role.Id,
                (_, role) => role.Name!)
            .Where(roleName => roleName != null)
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<Guid>> GetActiveUserIdsInRoleAsync(
        string roleName,
        CancellationToken cancellationToken = default) =>
        await BuildActiveUsersInRoleQuery(roleName)
            .Select(user => user.Id)
            .Distinct()
            .ToArrayAsync(cancellationToken);

    public async Task<IReadOnlyCollection<Guid>> GetActiveUserIdsInRoleForWarehouseAsync(
        string roleName,
        Guid warehouseId,
        CancellationToken cancellationToken = default) =>
        await BuildActiveUsersInRoleQuery(roleName)
            .Where(user => user.UserWarehouseMappings.Any(mapping =>
                mapping.IsActive &&
                mapping.WarehouseId == warehouseId &&
                mapping.Warehouse != null &&
                mapping.Warehouse.IsActive))
            .Select(user => user.Id)
            .Distinct()
            .ToArrayAsync(cancellationToken);

    private IQueryable<Domain.Entities.Identity.ApplicationUser> BuildActiveUsersInRoleQuery(string roleName) =>
        _dbContext.Users
            .AsNoTracking()
            .Where(user => user.IsActive)
            .Where(user => _dbContext.UserRoles.Any(userRole =>
                userRole.UserId == user.Id &&
                _dbContext.Roles.Any(role =>
                    role.Id == userRole.RoleId &&
                    role.Name == roleName)));
}
