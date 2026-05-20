using StockManagement.Domain.Enums;

namespace StockManagement.Application.Invoices.Dtos;

public sealed class InvoiceDto
{
    public Guid Id { get; init; }

    public required string InvoiceNumber { get; init; }

    public InvoiceType Type { get; init; }

    public Guid? CustomerId { get; init; }

    public string? CustomerName { get; init; }

    public Guid? SupplierId { get; init; }

    public string? SupplierName { get; init; }

    public Guid WarehouseId { get; init; }

    public string? WarehouseName { get; init; }

    public string? WarehouseCode { get; init; }

    public DateTime InvoiceDate { get; init; }

    public decimal Subtotal { get; init; }

    public decimal VatTotal { get; init; }

    public decimal GrandTotal { get; init; }

    public string? Notes { get; init; }

    public Guid? CreatedByUserId { get; init; }

    public string? CreatedByEmail { get; init; }

    public DateTime CreatedOnUtc { get; init; }

    public IReadOnlyCollection<InvoiceLineDto> Lines { get; init; } = [];
}
