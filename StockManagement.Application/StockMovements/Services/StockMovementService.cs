using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Constants;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;
using StockManagement.Application.StockMovements.Dtos;
using StockManagement.Application.StockMovements.Validators;
using StockManagement.Domain.Entities.Invoices;
using StockManagement.Domain.Entities.Notifications;
using StockManagement.Domain.Entities.Products;
using StockManagement.Domain.Entities.Stock;
using StockManagement.Domain.Entities.Warehouses;
using StockManagement.Domain.Enums;

namespace StockManagement.Application.StockMovements.Services;

public sealed class StockMovementService : IStockMovementService
{
    private readonly IStockMovementRepository _stockMovementRepository;
    private readonly IWarehouseStockRepository _warehouseStockRepository;
    private readonly IProductRepository _productRepository;
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly ICustomerRepository _customerRepository;
    private readonly ISupplierRepository _supplierRepository;
    private readonly IInvoiceRepository _invoiceRepository;
    private readonly INotificationRepository _notificationRepository;
    private readonly IReplenishmentRequestRepository _replenishmentRequestRepository;
    private readonly StockOperationDtoValidator _validator;

    public StockMovementService(
        IStockMovementRepository stockMovementRepository,
        IWarehouseStockRepository warehouseStockRepository,
        IProductRepository productRepository,
        IWarehouseRepository warehouseRepository,
        ICustomerRepository customerRepository,
        ISupplierRepository supplierRepository,
        IInvoiceRepository invoiceRepository,
        INotificationRepository notificationRepository,
        IReplenishmentRequestRepository replenishmentRequestRepository,
        StockOperationDtoValidator validator)
    {
        _stockMovementRepository = stockMovementRepository;
        _warehouseStockRepository = warehouseStockRepository;
        _productRepository = productRepository;
        _warehouseRepository = warehouseRepository;
        _customerRepository = customerRepository;
        _supplierRepository = supplierRepository;
        _invoiceRepository = invoiceRepository;
        _notificationRepository = notificationRepository;
        _replenishmentRequestRepository = replenishmentRequestRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<StockMovementDto>> GetAllAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var movements = await _stockMovementRepository.GetAllAsync(scope, cancellationToken);
        return movements.Select(Map).ToArray();
    }

    public async Task<IReadOnlyCollection<StockMovementDto>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var movements = await _stockMovementRepository.GetByWarehouseIdAsync(warehouseId, scope, cancellationToken);
        return movements.Select(Map).ToArray();
    }

    public async Task<ServiceResult<StockMovementDto>> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var movement = await _stockMovementRepository.GetByIdAsync(id, scope, cancellationToken);

        return movement is null
            ? ServiceResult<StockMovementDto>.Failure(NotFound("Stock movement was not found."))
            : ServiceResult<StockMovementDto>.Success(Map(movement));
    }

    public Task<ServiceResult<StockMovementDto>> StockInAsync(
        StockOperationDto request,
        Guid? userId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        ApplyStockChangeAsync(request, userId, scope, StockMovementType.Inbound, cancellationToken);

    public Task<ServiceResult<StockMovementDto>> StockOutAsync(
        StockOperationDto request,
        Guid? userId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default) =>
        ApplyStockChangeAsync(request, userId, scope, StockMovementType.Outbound, cancellationToken);

    private async Task<ServiceResult<StockMovementDto>> ApplyStockChangeAsync(
        StockOperationDto request,
        Guid? userId,
        OperationalAccessScope scope,
        StockMovementType movementType,
        CancellationToken cancellationToken)
    {
        var validationErrors = await ValidateAsync(request, scope, movementType, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<StockMovementDto>.Failure(validationErrors);
        }

        var lines = GetOperationLines(request);
        var products = new Dictionary<Guid, Product>();
        var movements = new List<StockMovement>();
        var occurredOnUtc = DateTime.UtcNow;

        foreach (var line in lines)
        {
            var warehouseId = ResolveWarehouseId(request, line);
            var product = (await _productRepository.GetByIdAsync(line.ProductId, cancellationToken))!;
            products[line.ProductId] = product;

            var warehouseStock = await _warehouseStockRepository.GetByProductAndWarehouseAsync(
                line.ProductId,
                warehouseId,
                cancellationToken);
            var previousQuantityOnHand = warehouseStock?.QuantityOnHand ?? 0m;

            if (movementType == StockMovementType.Inbound && warehouseStock is null)
            {
                warehouseStock = new WarehouseStock
                {
                    Id = Guid.NewGuid(),
                    ProductId = line.ProductId,
                    WarehouseId = warehouseId,
                    QuantityOnHand = 0,
                    QuantityReserved = 0
                };

                await _warehouseStockRepository.AddAsync(warehouseStock, cancellationToken);
            }

            if (warehouseStock is null)
            {
                return ServiceResult<StockMovementDto>.Failure(Validation(
                    "Warehouse stock does not exist for the selected product and warehouse.",
                    nameof(request.WarehouseId)));
            }

            if (movementType == StockMovementType.Outbound)
            {
                warehouseStock.QuantityOnHand -= line.Quantity;
            }
            else
            {
                warehouseStock.QuantityOnHand += line.Quantity;
            }

            warehouseStock.ModifiedOnUtc = occurredOnUtc;

            var movement = new StockMovement
            {
                Id = Guid.NewGuid(),
                ProductId = line.ProductId,
                WarehouseId = warehouseId,
                MovementType = movementType,
                OperationType = request.OperationType,
                Quantity = line.Quantity,
                Reason = Normalize(request.Description),
                PerformedByUserId = userId,
                CustomerId = request.OperationType == StockOperationType.Sales ? request.CustomerId : null,
                SupplierId = request.OperationType == StockOperationType.Purchase ? request.SupplierId : null,
                OccurredOnUtc = occurredOnUtc
            };

            movements.Add(movement);
            await _stockMovementRepository.AddAsync(movement, cancellationToken);
            await CreateStockMovementNotificationAsync(warehouseStock, movementType, previousQuantityOnHand, cancellationToken);
            await CreateCriticalStockNotificationsIfNeededAsync(warehouseStock, previousQuantityOnHand, cancellationToken);
        }

        await CreateInvoiceIfNeededAsync(request, movementType, userId, products, cancellationToken);
        await CompletePurchaseReceiptIfNeededAsync(request, movementType, cancellationToken);
        await _stockMovementRepository.SaveChangesAsync(cancellationToken);

        var firstMovement = movements[0];
        firstMovement.Product = products[firstMovement.ProductId];
        firstMovement.Warehouse = await _warehouseRepository.GetByIdAsync(firstMovement.WarehouseId, cancellationToken);
        firstMovement.Customer = firstMovement.CustomerId.HasValue
            ? await _customerRepository.GetByIdAsync(firstMovement.CustomerId.Value, cancellationToken)
            : null;
        firstMovement.Supplier = firstMovement.SupplierId.HasValue
            ? await _supplierRepository.GetByIdAsync(firstMovement.SupplierId.Value, cancellationToken)
            : null;

        return ServiceResult<StockMovementDto>.Success(Map(firstMovement));
    }

    private async Task CreateInvoiceIfNeededAsync(
        StockOperationDto request,
        StockMovementType movementType,
        Guid? userId,
        IReadOnlyDictionary<Guid, Product> products,
        CancellationToken cancellationToken)
    {
        var invoiceType = ResolveInvoiceType(request, movementType);
        if (!invoiceType.HasValue)
        {
            return;
        }

        var occurredOnUtc = DateTime.UtcNow;
        var invoiceLines = GetOperationLines(request).Select(line =>
        {
            var product = products[line.ProductId];
            var vatRate = product.Category?.VatRate ?? 0m;
            var lineSubtotal = RoundMoney(line.Quantity * product.UnitPrice);
            var vatAmount = RoundMoney(lineSubtotal * vatRate / 100m);

            return new InvoiceLine
            {
                Id = Guid.NewGuid(),
                ProductId = line.ProductId,
                Quantity = line.Quantity,
                UnitPrice = product.UnitPrice,
                VatRate = vatRate,
                VatAmount = vatAmount,
                LineTotal = lineSubtotal + vatAmount
            };
        }).ToArray();
        var subtotal = invoiceLines.Sum(line => RoundMoney(line.Quantity * line.UnitPrice));
        var vatAmountTotal = invoiceLines.Sum(line => line.VatAmount);
        var lineTotal = invoiceLines.Sum(line => line.LineTotal);

        var invoice = new Invoice
        {
            Id = Guid.NewGuid(),
            InvoiceNumber = await GenerateInvoiceNumberAsync(invoiceType.Value, occurredOnUtc.Year, cancellationToken),
            Type = invoiceType.Value,
            CustomerId = invoiceType.Value == InvoiceType.Sales ? request.CustomerId : null,
            SupplierId = invoiceType.Value == InvoiceType.Purchase ? request.SupplierId : null,
            WarehouseId = ResolveInvoiceWarehouseId(request),
            InvoiceDate = occurredOnUtc,
            Subtotal = subtotal,
            VatTotal = vatAmountTotal,
            GrandTotal = lineTotal,
            Notes = Normalize(request.Description),
            CreatedOnUtc = occurredOnUtc,
            CreatedByUserId = userId,
            Lines = invoiceLines
        };

        await _invoiceRepository.AddAsync(invoice, cancellationToken);
    }

    private static InvoiceType? ResolveInvoiceType(StockOperationDto request, StockMovementType movementType)
    {
        if (movementType == StockMovementType.Outbound &&
            request.OperationType == StockOperationType.Sales &&
            request.CustomerId.HasValue)
        {
            return InvoiceType.Sales;
        }

        if (movementType == StockMovementType.Inbound &&
            request.OperationType == StockOperationType.Purchase &&
            request.SupplierId.HasValue)
        {
            return InvoiceType.Purchase;
        }

        return null;
    }

    private async Task<string> GenerateInvoiceNumberAsync(
        InvoiceType type,
        int year,
        CancellationToken cancellationToken)
    {
        var latestInvoiceNumber = await _invoiceRepository.GetLatestInvoiceNumberAsync(type, year, cancellationToken);
        var nextSequence = ParseInvoiceSequence(latestInvoiceNumber) + 1;
        var prefix = type == InvoiceType.Sales ? "SAT" : "ALS";

        return $"{prefix}-{year}-{nextSequence:0000}";
    }

    private static int ParseInvoiceSequence(string? invoiceNumber)
    {
        if (string.IsNullOrWhiteSpace(invoiceNumber))
        {
            return 0;
        }

        var sequenceStart = invoiceNumber.LastIndexOf('-');
        return sequenceStart >= 0 &&
            int.TryParse(invoiceNumber[(sequenceStart + 1)..], out var sequence)
                ? sequence
                : 0;
    }

    private async Task CompletePurchaseReceiptIfNeededAsync(
        StockOperationDto request,
        StockMovementType movementType,
        CancellationToken cancellationToken)
    {
        if (movementType != StockMovementType.Inbound)
        {
            return;
        }

        var lines = GetOperationLines(request);
        if (lines.Count != 1)
        {
            return;
        }

        var line = lines[0];
        var warehouseId = ResolveWarehouseId(request, line);

        var approvedRequest = request.ReplenishmentRequestId.HasValue
            ? await _replenishmentRequestRepository.GetTrackedByIdAsync(request.ReplenishmentRequestId.Value, cancellationToken)
            : await _replenishmentRequestRepository.GetOldestApprovedPurchaseRequestAsync(
                line.ProductId,
                warehouseId,
                cancellationToken);

        if (approvedRequest is null ||
            approvedRequest.Type != ReplenishmentRequestType.Purchase ||
            approvedRequest.Status != ReplenishmentRequestStatus.Approved ||
            approvedRequest.ProductId != line.ProductId ||
            approvedRequest.TargetWarehouseId != warehouseId ||
            line.Quantity < approvedRequest.RequestedQuantity)
        {
            return;
        }

        approvedRequest.Status = ReplenishmentRequestStatus.Delivered;
        approvedRequest.ModifiedOnUtc = DateTime.UtcNow;

        await _notificationRepository.AddAsync(new Notification
        {
            Id = Guid.NewGuid(),
            UserId = approvedRequest.RequestedByUserId,
            ProductId = approvedRequest.ProductId,
            WarehouseId = approvedRequest.TargetWarehouseId,
            Type = NotificationType.PurchaseDelivered,
            Title = "Stock received for approved purchase",
            Message = "An approved purchase request was marked as delivered after stock-in was recorded.",
            RedirectUrl = "/replenishment",
            IsRead = false
        }, cancellationToken);
    }

    private async Task CreateStockMovementNotificationAsync(
        WarehouseStock warehouseStock,
        StockMovementType movementType,
        decimal previousQuantityOnHand,
        CancellationToken cancellationToken)
    {
        warehouseStock.Product ??= await _productRepository.GetByIdAsync(warehouseStock.ProductId, cancellationToken);
        warehouseStock.Warehouse ??= await _warehouseRepository.GetByIdAsync(warehouseStock.WarehouseId, cancellationToken);

        var productName = warehouseStock.Product?.Name ?? "Product";
        var warehouseName = warehouseStock.Warehouse?.Name ?? "warehouse";

        var notificationDefinition = movementType switch
        {
            StockMovementType.Inbound when previousQuantityOnHand <= 0m => (
                Type: NotificationType.InitialStockAdded,
                Title: "Initial stock added",
                Message: $"{productName} received initial stock in {warehouseName}."
            ),
            StockMovementType.Inbound => (
                Type: NotificationType.StockIn,
                Title: "Stock added",
                Message: $"{productName} stock was increased in {warehouseName}."
            ),
            StockMovementType.Outbound => (
                Type: NotificationType.StockOut,
                Title: "Stock removed",
                Message: $"{productName} stock was reduced in {warehouseName}."
            ),
            _ => (
                Type: NotificationType.StockMovement,
                Title: "Stock movement recorded",
                Message: $"A stock movement was recorded for {productName} in {warehouseName}."
            )
        };

        await _notificationRepository.AddAsync(new Notification
        {
            Id = Guid.NewGuid(),
            ProductId = warehouseStock.ProductId,
            WarehouseId = warehouseStock.WarehouseId,
            Type = notificationDefinition.Type,
            Title = notificationDefinition.Title,
            Message = notificationDefinition.Message,
            RedirectUrl = "/stock-movements",
            IsRead = false
        }, cancellationToken);
    }

    private async Task CreateCriticalStockNotificationsIfNeededAsync(
        WarehouseStock warehouseStock,
        decimal previousQuantityOnHand,
        CancellationToken cancellationToken)
    {
        warehouseStock.Product ??= await _productRepository.GetByIdAsync(warehouseStock.ProductId, cancellationToken);
        warehouseStock.Warehouse ??= await _warehouseRepository.GetByIdAsync(warehouseStock.WarehouseId, cancellationToken);

        var criticalThreshold = warehouseStock.Product?.CriticalStockLevel ?? StockConstants.CriticalStockThreshold;
        var wasCritical = previousQuantityOnHand > 0m && previousQuantityOnHand <= criticalThreshold;
        var isCritical = warehouseStock.QuantityOnHand > 0m && warehouseStock.QuantityOnHand <= criticalThreshold;

        if (wasCritical == isCritical)
        {
            return;
        }

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            ProductId = warehouseStock.ProductId,
            WarehouseId = warehouseStock.WarehouseId,
            Type = isCritical ? NotificationType.CriticalStockAlert : NotificationType.CriticalStockResolved,
            Title = isCritical ? "Critical stock alert" : "Critical stock resolved",
            Message = isCritical
                ? $"{warehouseStock.Product?.Name ?? "Product"} is at critical stock in {warehouseStock.Warehouse?.Name ?? "warehouse"}."
                : $"{warehouseStock.Product?.Name ?? "Product"} is no longer at critical stock in {warehouseStock.Warehouse?.Name ?? "warehouse"}.",
            RedirectUrl = "/warehouse-stocks",
            IsRead = false
        };

        await _notificationRepository.AddAsync(notification, cancellationToken);
    }

    private async Task<IReadOnlyCollection<ServiceError>> ValidateAsync(
        StockOperationDto request,
        OperationalAccessScope scope,
        StockMovementType movementType,
        CancellationToken cancellationToken)
    {
        var errors = _validator.Validate(request).Errors.Select(error => new ServiceError
        {
            Type = ErrorType.Validation,
            Field = error.Field,
            Message = error.Message
        }).ToList();

        if (!scope.HasGlobalWarehouseAccess && scope.WarehouseIds.Count == 0)
        {
            errors.Add(Validation("No warehouse assignment was found for your account. Please contact a SuperAdmin."));
            return errors;
        }

        var lines = GetOperationLines(request);
        var validLines = lines.Where(line => line.ProductId != Guid.Empty && line.Quantity > 0).ToArray();
        var requestedWarehouseIds = validLines
            .Select(line => ResolveWarehouseId(request, line))
            .Where(warehouseId => warehouseId != Guid.Empty)
            .Distinct()
            .ToArray();

        foreach (var warehouseId in requestedWarehouseIds)
        {
            if (!scope.HasWarehouseAccess(warehouseId))
            {
                errors.Add(Validation("You do not have access to the selected warehouse.", nameof(request.WarehouseId)));
                return errors;
            }
        }

        foreach (var line in validLines)
        {
            if (await _productRepository.GetByIdAsync(line.ProductId, cancellationToken) is null)
            {
                errors.Add(Validation("Product was not found.", nameof(line.ProductId)));
            }
        }

        foreach (var warehouseId in requestedWarehouseIds)
        {
            var warehouse = await _warehouseRepository.GetByIdAsync(warehouseId, cancellationToken);

            if (warehouse is null)
            {
                errors.Add(Validation("Warehouse was not found.", nameof(request.WarehouseId)));
            }
            else if (!warehouse.IsActive)
            {
                errors.Add(Validation("The selected warehouse is inactive.", nameof(request.WarehouseId)));
            }
        }

        if (movementType == StockMovementType.Outbound)
        {
            foreach (var productGroup in validLines.GroupBy(line => new { line.ProductId, WarehouseId = ResolveWarehouseId(request, line) }))
            {
                if (productGroup.Key.WarehouseId == Guid.Empty)
                {
                    continue;
                }

                var warehouseStock = await _warehouseStockRepository.GetByProductAndWarehouseAsync(
                    productGroup.Key.ProductId,
                    productGroup.Key.WarehouseId,
                    cancellationToken);

                if (warehouseStock is null)
                {
                    errors.Add(Validation(
                        "Warehouse stock does not exist for the selected product and warehouse.",
                        nameof(request.WarehouseId)));
                    continue;
                }

                var requestedQuantity = productGroup.Sum(line => line.Quantity);
                var availableQuantity = warehouseStock.QuantityOnHand - warehouseStock.QuantityReserved;

                if (availableQuantity < requestedQuantity)
                {
                    errors.Add(Validation(
                        "Insufficient stock for this warehouse.",
                        nameof(request.Quantity)));
                }
            }
        }

        if (movementType == StockMovementType.Inbound && request.OperationType == StockOperationType.Sales)
        {
            errors.Add(Validation("Sales type is only available for stock-out.", nameof(request.OperationType)));
        }

        if (movementType == StockMovementType.Outbound && request.OperationType == StockOperationType.Purchase)
        {
            errors.Add(Validation("Purchase type is only available for stock-in.", nameof(request.OperationType)));
        }

        if (movementType == StockMovementType.Outbound && request.OperationType == StockOperationType.Sales)
        {
            if (!request.CustomerId.HasValue)
            {
                errors.Add(Validation("Customer is required for sales stock-out.", nameof(request.CustomerId)));
            }
            else
            {
                var customer = await _customerRepository.GetByIdAsync(request.CustomerId.Value, cancellationToken);

                if (customer is null)
                {
                    errors.Add(Validation("Customer was not found.", nameof(request.CustomerId)));
                }
                else if (!customer.IsActive)
                {
                    errors.Add(Validation("The selected customer is inactive.", nameof(request.CustomerId)));
                }
            }
        }

        if (movementType == StockMovementType.Inbound && request.OperationType == StockOperationType.Purchase)
        {
            if (!request.SupplierId.HasValue)
            {
                errors.Add(Validation("Supplier is required for purchase stock-in.", nameof(request.SupplierId)));
            }
            else
            {
                var supplier = await _supplierRepository.GetByIdAsync(request.SupplierId.Value, cancellationToken);

                if (supplier is null)
                {
                    errors.Add(Validation("Supplier was not found.", nameof(request.SupplierId)));
                }
                else if (!supplier.IsActive)
                {
                    errors.Add(Validation("The selected supplier is inactive.", nameof(request.SupplierId)));
                }
            }
        }

        if (request.ReplenishmentRequestId.HasValue)
        {
            var replenishmentRequest = await _replenishmentRequestRepository.GetTrackedByIdAsync(
                request.ReplenishmentRequestId.Value,
                cancellationToken);

            if (replenishmentRequest is null ||
                replenishmentRequest.Type != ReplenishmentRequestType.Purchase ||
                replenishmentRequest.Status != ReplenishmentRequestStatus.Approved)
            {
                errors.Add(Validation("The related purchase request is not available for stock receipt."));
            }
        }

        return errors;
    }

    private static StockMovementDto Map(StockMovement movement) => new()
    {
        Id = movement.Id,
        ProductId = movement.ProductId,
        ProductName = movement.Product?.Name,
        ProductSku = movement.Product?.SKU,
        WarehouseId = movement.WarehouseId,
        WarehouseName = movement.Warehouse?.Name,
        WarehouseCode = movement.Warehouse?.Code,
        MovementType = movement.MovementType,
        OperationType = movement.OperationType,
        Quantity = movement.Quantity,
        Description = movement.Reason,
        CreatedByUserId = movement.PerformedByUserId,
        CreatedByEmail = movement.PerformedByUser?.Email,
        CustomerId = movement.CustomerId,
        CustomerName = movement.Customer?.Name,
        SupplierId = movement.SupplierId,
        SupplierName = movement.Supplier?.Name,
        TimestampUtc = AsUtc(movement.OccurredOnUtc)
    };

    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static IReadOnlyList<StockOperationLineDto> GetOperationLines(StockOperationDto request)
    {
        if (request.Lines.Count > 0)
        {
            return request.Lines.Select(line => new StockOperationLineDto
            {
                WarehouseId = ResolveWarehouseId(request, line),
                ProductId = line.ProductId,
                Quantity = line.Quantity
            }).ToArray();
        }

        return
        [
            new StockOperationLineDto
            {
                WarehouseId = request.WarehouseId,
                ProductId = request.ProductId,
                Quantity = request.Quantity
            }
        ];
    }

    private static Guid ResolveWarehouseId(StockOperationDto request, StockOperationLineDto line) =>
        line.WarehouseId != Guid.Empty ? line.WarehouseId : request.WarehouseId;

    private static Guid ResolveInvoiceWarehouseId(StockOperationDto request)
    {
        var lines = GetOperationLines(request);
        return lines.Count > 0 ? lines[0].WarehouseId : request.WarehouseId;
    }

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static decimal RoundMoney(decimal value) =>
        Math.Round(value, 2, MidpointRounding.AwayFromZero);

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
