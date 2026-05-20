namespace StockManagement.API.Contracts.Users;

public sealed class UpdateUserWarehousesRequest
{
    public IReadOnlyCollection<Guid> WarehouseIds { get; set; } = [];
}
