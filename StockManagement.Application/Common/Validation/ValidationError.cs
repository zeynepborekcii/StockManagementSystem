namespace StockManagement.Application.Common.Validation;

public sealed class ValidationError
{
    public required string Field { get; init; }

    public required string Message { get; init; }
}
