namespace StockManagement.API.Contracts.Users;

public sealed class UserListItemResponse
{
    public required Guid Id { get; set; }

    public required string Email { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public required IReadOnlyCollection<string> Roles { get; set; }

    public required IReadOnlyCollection<Guid> AssignedWarehouseIds { get; set; }

    public required IReadOnlyCollection<UserWarehouseSummaryResponse> AssignedWarehouses { get; set; }

    public bool IsActive { get; set; }
}
