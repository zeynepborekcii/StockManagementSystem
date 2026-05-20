namespace StockManagement.Application.Warehouses.Dtos;

public sealed class WarehouseDto
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public required string Code { get; init; }

    public string? Description { get; init; }

    public string? Address { get; init; }

    public bool IsActive { get; init; }
}
