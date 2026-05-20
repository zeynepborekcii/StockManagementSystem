namespace StockManagement.API.Contracts.Auth;

public sealed class UpdateProfileRequest
{
    public required string Email { get; set; }

    public string? FirstName { get; set; }

    public string? LastName { get; set; }

    public string? AvatarUrl { get; set; }
}
