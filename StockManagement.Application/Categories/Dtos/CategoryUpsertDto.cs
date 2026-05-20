namespace StockManagement.Application.Categories.Dtos;

public sealed class CategoryUpsertDto
{
    public required string Name { get; set; }

    public string? Description { get; set; }

    public decimal VatRate { get; set; } = 20m;

    public bool IsActive { get; set; } = true;
}
