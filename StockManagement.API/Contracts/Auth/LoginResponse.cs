namespace StockManagement.API.Contracts.Auth;

public sealed class LoginResponse
{
    public required string AccessToken { get; set; }

    public required DateTime ExpiresAtUtc { get; set; }

    public required UserProfileResponse User { get; set; }
}
