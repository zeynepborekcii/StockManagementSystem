using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Enums;
using StockManagement.Application.Common.Security;

namespace StockManagement.Application.Abstractions.Persistence;

public interface IInvoiceRepository
{
    Task<List<Invoice>> GetByTypeAsync(
        InvoiceType type,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<Invoice?> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<string?> GetLatestInvoiceNumberAsync(
        InvoiceType type,
        int year,
        CancellationToken cancellationToken = default);

    Task AddAsync(Invoice invoice, CancellationToken cancellationToken = default);
}
