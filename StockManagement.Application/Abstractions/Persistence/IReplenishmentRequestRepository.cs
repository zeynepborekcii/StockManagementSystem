using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.ReplenishmentRequests;

namespace StockManagement.Application.Abstractions.Persistence;

public interface IReplenishmentRequestRepository
{
    Task<List<ReplenishmentRequest>> GetAllAsync(CancellationToken cancellationToken = default);

    Task<List<ReplenishmentRequest>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ReplenishmentRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ReplenishmentRequest?> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<ReplenishmentRequest?> GetTrackedByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ReplenishmentRequest?> GetOldestApprovedPurchaseRequestAsync(
        Guid productId,
        Guid targetWarehouseId,
        CancellationToken cancellationToken = default);

    Task AddAsync(ReplenishmentRequest request, CancellationToken cancellationToken = default);

    Task SaveChangesAsync(CancellationToken cancellationToken = default);
}
