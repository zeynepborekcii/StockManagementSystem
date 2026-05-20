namespace StockManagement.API.Contracts.Users;

public sealed class UserWarehouseSummaryResponse
{
    public required Guid Id { get; set; }

    public required string Name { get; set; }

    public required string Code { get; set; }
}
