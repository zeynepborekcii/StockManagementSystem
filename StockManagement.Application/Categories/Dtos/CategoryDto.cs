namespace StockManagement.Application.Categories.Dtos;

public sealed class CategoryDto
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public string? Description { get; init; }

    public decimal VatRate { get; init; }

    public bool IsActive { get; init; }
}
