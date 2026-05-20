using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;
using StockManagement.Application.Invoices.Dtos;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Enums;

namespace StockManagement.Application.Invoices.Services;

public sealed class InvoiceService : IInvoiceService
{
    private readonly IInvoiceRepository _invoiceRepository;

    public InvoiceService(IInvoiceRepository invoiceRepository)
    {
        _invoiceRepository = invoiceRepository;
    }

    public async Task<IReadOnlyCollection<InvoiceDto>> GetSalesAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var invoices = await _invoiceRepository.GetByTypeAsync(InvoiceType.Sales, scope, cancellationToken);
        return invoices.Select(Map).ToArray();
    }

    public async Task<IReadOnlyCollection<InvoiceDto>> GetPurchaseAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var invoices = await _invoiceRepository.GetByTypeAsync(InvoiceType.Purchase, scope, cancellationToken);
        return invoices.Select(Map).ToArray();
    }

    public async Task<ServiceResult<InvoiceDto>> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var invoice = await _invoiceRepository.GetByIdAsync(id, scope, cancellationToken);

        return invoice is null
            ? ServiceResult<InvoiceDto>.Failure(new ServiceError
            {
                Type = ErrorType.NotFound,
                Message = "Invoice was not found."
            })
            : ServiceResult<InvoiceDto>.Success(Map(invoice));
    }

    private static InvoiceDto Map(Invoice invoice) => new()
    {
        Id = invoice.Id,
        InvoiceNumber = invoice.InvoiceNumber,
        Type = invoice.Type,
        CustomerId = invoice.CustomerId,
        CustomerName = invoice.Customer?.Name,
        SupplierId = invoice.SupplierId,
        SupplierName = invoice.Supplier?.Name,
        WarehouseId = invoice.WarehouseId,
        WarehouseName = invoice.Warehouse?.Name,
        WarehouseCode = invoice.Warehouse?.Code,
        InvoiceDate = AsUtc(invoice.InvoiceDate),
        Subtotal = invoice.Subtotal,
        VatTotal = invoice.VatTotal,
        GrandTotal = invoice.GrandTotal,
        Notes = invoice.Notes,
        CreatedByUserId = invoice.CreatedByUserId,
        CreatedByEmail = invoice.CreatedByUser?.Email,
        CreatedOnUtc = AsUtc(invoice.CreatedOnUtc),
        Lines = invoice.Lines.Select(line => new InvoiceLineDto
        {
            Id = line.Id,
            ProductId = line.ProductId,
            ProductName = line.Product?.Name,
            ProductSku = line.Product?.SKU,
            Quantity = line.Quantity,
            UnitPrice = line.UnitPrice,
            VatRate = line.VatRate,
            VatAmount = line.VatAmount,
            LineTotal = line.LineTotal
        }).ToArray()
    };

    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);
}
