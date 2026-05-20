using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;
using StockManagement.Application.ReplenishmentRequests.Dtos;
using StockManagement.Application.ReplenishmentRequests.Validators;
using StockManagement.Domain.Constants;
using StockManagement.Domain.Entities.Notifications;
using StockManagement.Domain.Entities.ReplenishmentRequests;
using StockManagement.Domain.Entities.Stock;
using StockManagement.Domain.Enums;

namespace StockManagement.Application.ReplenishmentRequests.Services;

public sealed class ReplenishmentRequestService : IReplenishmentRequestService
{
    private readonly IReplenishmentRequestRepository _requestRepository;
    private readonly IProductRepository _productRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly IWarehouseStockRepository _warehouseStockRepository;
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly ReplenishmentRequestValidator _validator;
    private readonly ISupplierLookupRepository _supplierLookupRepository;
    private readonly IUserLookupRepository _userLookupRepository;

    public ReplenishmentRequestService(
        IReplenishmentRequestRepository requestRepository,
        IProductRepository productRepository,
        IWarehouseRepository warehouseRepository,
        IWarehouseStockRepository warehouseStockRepository,
        IStockMovementRepository stockMovementRepository,
        INotificationRepository notificationRepository,
        ISupplierLookupRepository supplierLookupRepository,
        IUserLookupRepository userLookupRepository,
        ReplenishmentRequestValidator validator)
    {
        _requestRepository = requestRepository;
        _productRepository = productRepository;
        _warehouseRepository = warehouseRepository;
        _warehouseStockRepository = warehouseStockRepository;
        _stockMovementRepository = stockMovementRepository;
        _notificationRepository = notificationRepository;
        _supplierLookupRepository = supplierLookupRepository;
        _userLookupRepository = userLookupRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<ReplenishmentRequestDto>> GetAllAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var requests = await _requestRepository.GetAllAsync(scope, cancellationToken);
        return requests
            .Where(request => request.Type == ReplenishmentRequestType.Purchase)
            .Select(Map)
            .ToArray();
    }

    public async Task<ServiceResult<ReplenishmentRequestDto>> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var request = await _requestRepository.GetByIdAsync(id, scope, cancellationToken);

        return request is null
            ? ServiceResult<ReplenishmentRequestDto>.Failure(NotFound("Replenishment request was not found."))
            : ServiceResult<ReplenishmentRequestDto>.Success(Map(request));
    }

    public async Task<ServiceResult> ExecuteDirectTransferAsync(
        CreateTransferRequestDto request,
        Guid? performedByUserId,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidateDirectTransferAsync(request, cancellationToken);
        if (errors.Count > 0)
        {
            return ServiceResult.Failure(errors);
        }

        var sourceWarehouseStock = await _warehouseStockRepository.GetByProductAndWarehouseAsync(
            request.ProductId,
            request.SourceWarehouseId,
            cancellationToken);

        if (sourceWarehouseStock is null)
        {
            return ServiceResult.Failure(Validation("Warehouse stock does not exist for the selected product and warehouse."));
        }

        var targetWarehouseStock = await _warehouseStockRepository.GetByProductAndWarehouseAsync(
            request.ProductId,
            request.TargetWarehouseId,
            cancellationToken);

        if (targetWarehouseStock is null)
        {
            targetWarehouseStock = new WarehouseStock
            {
                Id = Guid.NewGuid(),
                ProductId = request.ProductId,
                WarehouseId = request.TargetWarehouseId,
                QuantityOnHand = 0,
                QuantityReserved = 0
            };

            await _warehouseStockRepository.AddAsync(targetWarehouseStock, cancellationToken);
        }

        var transferReason = Normalize(request.Note) ?? "Direct transfer by SuperAdmin";
        var occurredOnUtc = DateTime.UtcNow;

        sourceWarehouseStock.QuantityOnHand -= request.RequestedQuantity;
        sourceWarehouseStock.ModifiedOnUtc = occurredOnUtc;
        targetWarehouseStock.QuantityOnHand += request.RequestedQuantity;
        targetWarehouseStock.ModifiedOnUtc = occurredOnUtc;

        await _stockMovementRepository.AddAsync(new StockMovement
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            WarehouseId = request.SourceWarehouseId,
            SourceWarehouseId = request.SourceWarehouseId,
            DestinationWarehouseId = request.TargetWarehouseId,
            MovementType = StockMovementType.TransferOut,
            Quantity = request.RequestedQuantity,
            Reason = transferReason,
            PerformedByUserId = performedByUserId,
            OccurredOnUtc = occurredOnUtc
        }, cancellationToken);

        await _stockMovementRepository.AddAsync(new StockMovement
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            WarehouseId = request.TargetWarehouseId,
            SourceWarehouseId = request.SourceWarehouseId,
            DestinationWarehouseId = request.TargetWarehouseId,
            MovementType = StockMovementType.TransferIn,
            Quantity = request.RequestedQuantity,
            Reason = transferReason,
            PerformedByUserId = performedByUserId,
            OccurredOnUtc = occurredOnUtc
        }, cancellationToken);

        await CreateDirectTransferNotificationAsync(request, cancellationToken);
        await _stockMovementRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    public async Task<ServiceResult<ReplenishmentRequestDto>> CreatePurchaseRequestAsync(
        CreatePurchaseRequestDto request,
        Guid? createdByUserId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var errors = await ValidatePurchaseAsync(request, scope, cancellationToken);
        if (errors.Count > 0)
        {
            return ServiceResult<ReplenishmentRequestDto>.Failure(errors);
        }

        var entity = new ReplenishmentRequest
        {
            Id = Guid.NewGuid(),
            Type = ReplenishmentRequestType.Purchase,
            ProductId = request.ProductId,
            TargetWarehouseId = request.TargetWarehouseId,
            SupplierId = request.SupplierId,
            RequestedQuantity = request.RequestedQuantity,
            Status = ReplenishmentRequestStatus.PendingApproval,
            RequestedByUserId = createdByUserId,
            RequestedOnUtc = DateTime.UtcNow,
            Note = Normalize(request.Note)
        };

        await _requestRepository.AddAsync(entity, cancellationToken);
        await CreateRequestNotificationAsync(entity, cancellationToken);
        await _requestRepository.SaveChangesAsync(cancellationToken);

        var hydrated = await _requestRepository.GetByIdAsync(entity.Id, cancellationToken) ?? entity;
        return ServiceResult<ReplenishmentRequestDto>.Success(Map(hydrated));
    }

    public async Task<ServiceResult<ReplenishmentRequestDto>> ApproveAsync(
        Guid id,
        Guid? approvedByUserId,
        CancellationToken cancellationToken = default)
    {
        var request = await _requestRepository.GetTrackedByIdAsync(id, cancellationToken);

        if (request is null)
        {
            return ServiceResult<ReplenishmentRequestDto>.Failure(NotFound("Replenishment request was not found."));
        }

        if (request.Status != ReplenishmentRequestStatus.PendingApproval)
        {
            return ServiceResult<ReplenishmentRequestDto>.Failure(Validation("Only pending approval requests can be approved."));
        }

        if (request.Type != ReplenishmentRequestType.Purchase)
        {
            return ServiceResult<ReplenishmentRequestDto>.Failure(Validation("Only purchase requests can be approved."));
        }

        request.Status = ReplenishmentRequestStatus.Approved;
        request.ApprovedByUserId = approvedByUserId;
        request.ApprovedOnUtc = DateTime.UtcNow;
        request.ModifiedOnUtc = DateTime.UtcNow;

        await CreateApprovalNotificationAsync(request, cancellationToken);

        await _requestRepository.SaveChangesAsync(cancellationToken);
        return ServiceResult<ReplenishmentRequestDto>.Success(Map(request));
    }

    public async Task<ServiceResult<ReplenishmentRequestDto>> RejectAsync(
        Guid id,
        Guid? approvedByUserId,
        CancellationToken cancellationToken = default)
    {
        var request = await _requestRepository.GetTrackedByIdAsync(id, cancellationToken);

        if (request is null)
        {
            return ServiceResult<ReplenishmentRequestDto>.Failure(NotFound("Replenishment request was not found."));
        }

        if (request.Status != ReplenishmentRequestStatus.PendingApproval)
        {
            return ServiceResult<ReplenishmentRequestDto>.Failure(Validation("Only pending approval requests can be rejected."));
        }

        if (request.Type != ReplenishmentRequestType.Purchase)
        {
            return ServiceResult<ReplenishmentRequestDto>.Failure(Validation("Only purchase requests can be rejected."));
        }

        request.Status = ReplenishmentRequestStatus.Rejected;
        request.ApprovedByUserId = approvedByUserId;
        request.ApprovedOnUtc = DateTime.UtcNow;
        request.ModifiedOnUtc = DateTime.UtcNow;

        await CreateRejectionNotificationAsync(request, cancellationToken);
        await _requestRepository.SaveChangesAsync(cancellationToken);
        return ServiceResult<ReplenishmentRequestDto>.Success(Map(request));
    }

    private async Task<IReadOnlyCollection<ServiceError>> ValidateDirectTransferAsync(
        CreateTransferRequestDto request,
        CancellationToken cancellationToken)
    {
        var errors = _validator.Validate(request).Errors.Select(ToValidationError).ToList();

        await ValidateCommonReferencesAsync(request.ProductId, request.TargetWarehouseId, OperationalAccessScope.Global(null), errors, cancellationToken);

        if (request.SourceWarehouseId != Guid.Empty)
        {
            var sourceWarehouse = await _warehouseRepository.GetByIdAsync(request.SourceWarehouseId, cancellationToken);

            if (sourceWarehouse is null)
            {
                errors.Add(new ServiceError
                {
                    Type = ErrorType.Validation,
                    Field = nameof(request.SourceWarehouseId),
                    Message = "Source warehouse was not found."
                });
            }
            else if (!sourceWarehouse.IsActive)
            {
                errors.Add(new ServiceError
                {
                    Type = ErrorType.Validation,
                    Field = nameof(request.SourceWarehouseId),
                    Message = "The source warehouse is inactive."
                });
            }
            else if (request.ProductId != Guid.Empty)
            {
                var sourceWarehouseStock = await _warehouseStockRepository.GetByProductAndWarehouseAsync(
                    request.ProductId,
                    request.SourceWarehouseId,
                    cancellationToken);

                if (sourceWarehouseStock is null || sourceWarehouseStock.QuantityOnHand <= 0m)
                {
                    errors.Add(new ServiceError
                    {
                        Type = ErrorType.Validation,
                        Field = nameof(request.SourceWarehouseId),
                        Message = "Warehouse stock does not exist for the selected product and warehouse."
                    });
                }
                else if ((sourceWarehouseStock.QuantityOnHand - sourceWarehouseStock.QuantityReserved) < request.RequestedQuantity)
                {
                    errors.Add(new ServiceError
                    {
                        Type = ErrorType.Validation,
                        Field = nameof(request.RequestedQuantity),
                        Message = "Insufficient stock for this warehouse."
                    });
                }
            }
        }

        return errors;
    }

    private async Task<IReadOnlyCollection<ServiceError>> ValidatePurchaseAsync(
        CreatePurchaseRequestDto request,
        OperationalAccessScope scope,
        CancellationToken cancellationToken)
    {
        var errors = _validator.Validate(request).Errors.Select(ToValidationError).ToList();

        if (!scope.HasGlobalWarehouseAccess && scope.WarehouseIds.Count == 0)
        {
            errors.Add(Validation("No warehouse assignment was found for your account. Please contact a SuperAdmin."));
            return errors;
        }

        await ValidateCommonReferencesAsync(request.ProductId, request.TargetWarehouseId, scope, errors, cancellationToken);

        if (request.SupplierId.HasValue &&
            request.SupplierId.Value != Guid.Empty &&
            !await _supplierLookupRepository.ExistsAsync(request.SupplierId.Value, cancellationToken))
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Validation,
                Field = nameof(request.SupplierId),
                Message = "Supplier was not found."
            });
        }

        return errors;
    }

    private async Task ValidateCommonReferencesAsync(
        Guid productId,
        Guid targetWarehouseId,
        OperationalAccessScope scope,
        List<ServiceError> errors,
        CancellationToken cancellationToken)
    {
        if (productId != Guid.Empty &&
            await _productRepository.GetByIdAsync(productId, cancellationToken) is null)
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Validation,
                Field = "ProductId",
                Message = "Product was not found."
            });
        }

        if (targetWarehouseId != Guid.Empty && !scope.HasWarehouseAccess(targetWarehouseId))
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Validation,
                Field = "TargetWarehouseId",
                Message = "You do not have access to the target warehouse."
            });
            return;
        }

        if (targetWarehouseId != Guid.Empty)
        {
            var targetWarehouse = await _warehouseRepository.GetByIdAsync(targetWarehouseId, cancellationToken);

            if (targetWarehouse is null)
            {
                errors.Add(new ServiceError
                {
                    Type = ErrorType.Validation,
                    Field = "TargetWarehouseId",
                    Message = "Target warehouse was not found."
                });
            }
            else if (!targetWarehouse.IsActive)
            {
                errors.Add(new ServiceError
                {
                    Type = ErrorType.Validation,
                    Field = "TargetWarehouseId",
                    Message = "The target warehouse is inactive."
                });
            }
        }
    }

    private async Task CreateRequestNotificationAsync(
        ReplenishmentRequest request,
        CancellationToken cancellationToken)
    {
        var recipientIds = new HashSet<Guid>();
        var creatorRoles = request.RequestedByUserId.HasValue
            ? await _userLookupRepository.GetRolesAsync(request.RequestedByUserId.Value, cancellationToken)
            : [];

        var isUserRequest = creatorRoles.Contains(RoleNames.User, StringComparer.OrdinalIgnoreCase);

        if (isUserRequest)
        {
            var warehouseAdminIds = await _userLookupRepository.GetActiveUserIdsInRoleForWarehouseAsync(
                RoleNames.Admin,
                request.TargetWarehouseId,
                cancellationToken);

            foreach (var adminId in warehouseAdminIds)
            {
                recipientIds.Add(adminId);
            }
        }

        var superAdminIds = await _userLookupRepository.GetActiveUserIdsInRoleAsync(
            RoleNames.SuperAdmin,
            cancellationToken);

        foreach (var superAdminId in superAdminIds)
        {
            recipientIds.Add(superAdminId);
        }

        await AddNotificationsAsync(
            recipientIds,
            request,
            "Purchase request created",
            "A purchase request was submitted and is waiting for SuperAdmin approval.",
            cancellationToken);
    }

    private async Task CreateApprovalNotificationAsync(
        ReplenishmentRequest request,
        CancellationToken cancellationToken)
    {
        await CreateDecisionNotificationAsync(
            request,
            "Purchase request approved",
            "Your purchase request was approved. Stock has not been updated yet. Stock-in will happen when the goods are received.",
            cancellationToken);
    }

    private async Task CreateRejectionNotificationAsync(
        ReplenishmentRequest request,
        CancellationToken cancellationToken)
    {
        await CreateDecisionNotificationAsync(
            request,
            "Purchase request rejected",
            "The purchase request was rejected by SuperAdmin.",
            cancellationToken);
    }

    private async Task CreateDecisionNotificationAsync(
        ReplenishmentRequest request,
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        var recipientIds = new HashSet<Guid>();

        if (request.RequestedByUserId.HasValue)
        {
            recipientIds.Add(request.RequestedByUserId.Value);
        }

        var warehouseAdminIds = await _userLookupRepository.GetActiveUserIdsInRoleForWarehouseAsync(
            RoleNames.Admin,
            request.TargetWarehouseId,
            cancellationToken);

        foreach (var adminId in warehouseAdminIds)
        {
            recipientIds.Add(adminId);
        }

        await AddNotificationsAsync(recipientIds, request, title, message, cancellationToken);
    }

    private async Task AddNotificationsAsync(
        IEnumerable<Guid> recipientIds,
        ReplenishmentRequest request,
        string title,
        string message,
        CancellationToken cancellationToken)
    {
        foreach (var recipientId in recipientIds)
        {
            await _notificationRepository.AddAsync(new Notification
            {
                Id = Guid.NewGuid(),
                ProductId = request.ProductId,
                WarehouseId = request.TargetWarehouseId,
                UserId = recipientId,
                Type = NotificationType.ReplenishmentRequest,
                Title = title,
                Message = message,
                RedirectUrl = "/replenishment",
                IsRead = false
            }, cancellationToken);
        }
    }

    private async Task CreateDirectTransferNotificationAsync(
        CreateTransferRequestDto request,
        CancellationToken cancellationToken)
    {
        await _notificationRepository.AddAsync(new Notification
        {
            Id = Guid.NewGuid(),
            ProductId = request.ProductId,
            WarehouseId = request.TargetWarehouseId,
            Type = NotificationType.StockMovement,
            Title = "Transfer completed",
            Message = "A SuperAdmin completed an inter-warehouse stock transfer.",
            RedirectUrl = "/stock-movements",
            IsRead = false
        }, cancellationToken);
    }

    private ReplenishmentRequestDto Map(ReplenishmentRequest request) => new()
    {
        Id = request.Id,
        Type = request.Type,
        ProductId = request.ProductId,
        ProductName = request.Product?.Name,
        ProductSku = request.Product?.SKU,
        TargetWarehouseId = request.TargetWarehouseId,
        TargetWarehouseName = request.TargetWarehouse?.Name,
        SourceWarehouseId = request.SourceWarehouseId,
        SourceWarehouseName = request.SourceWarehouse?.Name,
        SupplierId = request.SupplierId,
        SupplierName = request.Supplier?.Name,
        RequestedQuantity = request.RequestedQuantity,
        Status = request.Status,
        Note = request.Note,
        RequestedByUserId = request.RequestedByUserId,
        RequestedByEmail = request.RequestedByUser?.Email,
        RequestedOnUtc = AsUtc(request.RequestedOnUtc),
        ApprovedByUserId = request.ApprovedByUserId,
        ApprovedByEmail = request.ApprovedByUser?.Email,
        ApprovedOnUtc = AsUtc(request.ApprovedOnUtc)
    };

    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? AsUtc(DateTime? value) =>
        value.HasValue ? AsUtc(value.Value) : null;

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ServiceError ToValidationError(StockManagement.Application.Common.Validation.ValidationError error) => new()
    {
        Type = ErrorType.Validation,
        Field = error.Field,
        Message = error.Message
    };

    private static ServiceError NotFound(string message) => new()
    {
        Type = ErrorType.NotFound,
        Message = message
    };

    private static ServiceError Validation(string message, string? field = null) => new()
    {
        Type = ErrorType.Validation,
        Field = field,
        Message = message
    };
}
