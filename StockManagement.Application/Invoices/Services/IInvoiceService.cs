using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;
using StockManagement.Application.Invoices.Dtos;

namespace StockManagement.Application.Invoices.Services;

public interface IInvoiceService
{
    Task<IReadOnlyCollection<InvoiceDto>> GetSalesAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<InvoiceDto>> GetPurchaseAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<InvoiceDto>> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);
}
