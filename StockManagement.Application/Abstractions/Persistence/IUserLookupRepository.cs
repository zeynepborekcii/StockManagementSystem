namespace StockManagement.Application.Abstractions.Persistence;

public interface IUserLookupRepository
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<string>> GetRolesAsync(Guid id, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Guid>> GetActiveUserIdsInRoleAsync(string roleName, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<Guid>> GetActiveUserIdsInRoleForWarehouseAsync(
        string roleName,
        Guid warehouseId,
        CancellationToken cancellationToken = default);
}
