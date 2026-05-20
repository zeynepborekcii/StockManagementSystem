namespace StockManagement.Infrastructure.Authentication;

public sealed class TokenResult
{
    public required string AccessToken { get; init; }

    public required DateTime ExpiresAtUtc { get; init; }
}
