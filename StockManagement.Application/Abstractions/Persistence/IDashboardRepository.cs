using StockManagement.Application.Common.Security;

namespace StockManagement.Application.Abstractions.Persistence;

public interface IDashboardRepository
{
    Task<int> GetTotalProductsAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<int> GetTotalWarehousesAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);
}
