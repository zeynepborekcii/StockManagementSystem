namespace StockManagement.Application.Abstractions.Persistence;

public interface ISupplierLookupRepository
{
    Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken = default);
}
