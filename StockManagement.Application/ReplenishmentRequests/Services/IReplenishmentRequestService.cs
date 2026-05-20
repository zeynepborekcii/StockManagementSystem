using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.ReplenishmentRequests.Dtos;

namespace StockManagement.Application.ReplenishmentRequests.Services;

public interface IReplenishmentRequestService
{
    Task<IReadOnlyCollection<ReplenishmentRequestDto>> GetAllAsync(OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult<ReplenishmentRequestDto>> GetByIdAsync(Guid id, OperationalAccessScope scope, CancellationToken cancellationToken = default);

    Task<ServiceResult> ExecuteDirectTransferAsync(
        CreateTransferRequestDto request,
        Guid? performedByUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReplenishmentRequestDto>> CreatePurchaseRequestAsync(
        CreatePurchaseRequestDto request,
        Guid? createdByUserId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReplenishmentRequestDto>> ApproveAsync(
        Guid id,
        Guid? approvedByUserId,
        CancellationToken cancellationToken = default);

    Task<ServiceResult<ReplenishmentRequestDto>> RejectAsync(
        Guid id,
        Guid? approvedByUserId,
        CancellationToken cancellationToken = default);
}
