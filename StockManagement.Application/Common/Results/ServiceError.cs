namespace StockManagement.Application.Common.Results;

public sealed class ServiceError
{
    public required ErrorType Type { get; init; }

    public required string Message { get; init; }

    public string? Field { get; init; }
}
