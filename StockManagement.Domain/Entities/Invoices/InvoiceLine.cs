using StockManagement.Domain.Common;
using StockManagement.Domain.Entities.Products;

namespace StockManagement.Domain.Entities.Invoices;

public sealed class InvoiceLine : Entity
{
    public Guid InvoiceId { get; set; }

    public Invoice? Invoice { get; set; }

    public Guid ProductId { get; set; }

    public Product? Product { get; set; }

    public decimal Quantity { get; set; }

    public decimal UnitPrice { get; set; }

    public decimal VatRate { get; set; }

    public decimal VatAmount { get; set; }

    public decimal LineTotal { get; set; }
}
