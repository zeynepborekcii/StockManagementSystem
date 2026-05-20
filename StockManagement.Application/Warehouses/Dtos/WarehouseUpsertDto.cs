namespace StockManagement.Application.Warehouses.Dtos;

public sealed class WarehouseUpsertDto
{
    public required string Name { get; set; }

    public required string Code { get; set; }

    public string? Description { get; set; }

    public string? Address { get; set; }

    public bool IsActive { get; set; } = true;
}
