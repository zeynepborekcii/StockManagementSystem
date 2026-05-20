namespace StockManagement.Application.Invoices.Dtos;

public sealed class InvoiceLineDto
{
    public Guid Id { get; init; }

    public Guid ProductId { get; init; }

    public string? ProductName { get; init; }

    public string? ProductSku { get; init; }

    public decimal Quantity { get; init; }

    public decimal UnitPrice { get; init; }

    public decimal VatRate { get; init; }

    public decimal VatAmount { get; init; }

    public decimal LineTotal { get; init; }
}
