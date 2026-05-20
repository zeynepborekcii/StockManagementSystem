using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Constants;
using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.WarehouseStocks.Dtos;
using StockManagement.Domain.Entities.Stock;

namespace StockManagement.Application.WarehouseStocks.Services;

public sealed class WarehouseStockService : IWarehouseStockService
{
    private readonly IWarehouseStockRepository _warehouseStockRepository;

    public WarehouseStockService(IWarehouseStockRepository warehouseStockRepository)
    {
        _warehouseStockRepository = warehouseStockRepository;
    }

    public async Task<IReadOnlyCollection<WarehouseStockDto>> GetAllAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var warehouseStocks = await _warehouseStockRepository.GetAllAsync(scope, cancellationToken);
        return warehouseStocks.Select(Map).ToArray();
    }

    public async Task<IReadOnlyCollection<WarehouseStockDto>> GetCriticalAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var warehouseStocks = await _warehouseStockRepository.GetAllAsync(scope, cancellationToken);

        return warehouseStocks
            .Where(x => x.QuantityOnHand <= StockConstants.CriticalStockThreshold)
            .Select(Map)
            .ToArray();
    }

    public async Task<IReadOnlyCollection<WarehouseStockDto>> GetByWarehouseIdAsync(
        Guid warehouseId,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var warehouseStocks = await _warehouseStockRepository.GetByWarehouseIdAsync(warehouseId, scope, cancellationToken);
        return warehouseStocks.Select(Map).ToArray();
    }

    public async Task<ServiceResult<WarehouseStockDto>> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var warehouseStock = await _warehouseStockRepository.GetByIdAsync(id, scope, cancellationToken);

        return warehouseStock is null
            ? ServiceResult<WarehouseStockDto>.Failure(NotFound("Warehouse stock was not found."))
            : ServiceResult<WarehouseStockDto>.Success(Map(warehouseStock));
    }

    private static WarehouseStockDto Map(WarehouseStock warehouseStock) => new()
    {
        Id = warehouseStock.Id,
        ProductId = warehouseStock.ProductId,
        ProductName = warehouseStock.Product?.Name,
        ProductSku = warehouseStock.Product?.SKU,
        WarehouseId = warehouseStock.WarehouseId,
        WarehouseName = warehouseStock.Warehouse?.Name,
        WarehouseCode = warehouseStock.Warehouse?.Code,
        QuantityOnHand = warehouseStock.QuantityOnHand,
        QuantityReserved = warehouseStock.QuantityReserved,
        AvailableQuantity = warehouseStock.QuantityOnHand - warehouseStock.QuantityReserved,
        LastCountedOnUtc = AsUtc(warehouseStock.LastCountedOnUtc)
    };

    private static DateTime AsUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc ? value : DateTime.SpecifyKind(value, DateTimeKind.Utc);

    private static DateTime? AsUtc(DateTime? value) =>
        value.HasValue ? AsUtc(value.Value) : null;

    private static ServiceError NotFound(string message) => new()
    {
        Type = ErrorType.NotFound,
        Message = message
    };
}
