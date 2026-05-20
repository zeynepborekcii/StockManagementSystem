namespace StockManagement.Application.Common.Security;

public sealed record OperationalAccessScope(
    Guid? UserId,
    bool HasGlobalWarehouseAccess,
    IReadOnlySet<Guid> WarehouseIds)
{
    public static OperationalAccessScope Global(Guid? userId) =>
        new(userId, true, new HashSet<Guid>());

    public static OperationalAccessScope Limited(Guid? userId, IEnumerable<Guid> warehouseIds) =>
        new(userId, false, new HashSet<Guid>(warehouseIds));

    public bool HasWarehouseAccess(Guid warehouseId) =>
        HasGlobalWarehouseAccess || WarehouseIds.Contains(warehouseId);

    public bool HasWarehouseAccess(Guid? warehouseId) =>
        !warehouseId.HasValue || HasWarehouseAccess(warehouseId.Value);
}
