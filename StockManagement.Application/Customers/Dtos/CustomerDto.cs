namespace StockManagement.Application.Customers.Dtos;

public sealed class CustomerDto
{
    public Guid Id { get; init; }

    public required string Name { get; init; }

    public string? ContactPerson { get; init; }

    public string? Phone { get; init; }

    public string? Email { get; init; }

    public string? TaxNumber { get; init; }

    public string? Address { get; init; }

    public string? Notes { get; init; }

    public bool IsActive { get; init; }

    public DateTime CreatedOnUtc { get; init; }
}
