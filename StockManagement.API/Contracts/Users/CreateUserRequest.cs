namespace StockManagement.API.Contracts.Users;

public sealed class CreateUserRequest
{
    public required string Email { get; set; }

    public required string Password { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public required IReadOnlyCollection<string> Roles { get; set; }

    public IReadOnlyCollection<Guid> AssignedWarehouseIds { get; set; } = [];
}
