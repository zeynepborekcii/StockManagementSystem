using StockManagement.Application.Common.Validation;
using StockManagement.Application.ReplenishmentRequests.Dtos;

namespace StockManagement.Application.ReplenishmentRequests.Validators;

public sealed class ReplenishmentRequestValidator
{
    public ValidationResult Validate(CreateTransferRequestDto model)
    {
        var result = ValidateCommon(model.ProductId, model.TargetWarehouseId, model.RequestedQuantity, model.Note);

        if (model.SourceWarehouseId == Guid.Empty)
        {
            result.Add(nameof(model.SourceWarehouseId), "SourceWarehouseId is required.");
        }

        if (model.SourceWarehouseId == model.TargetWarehouseId &&
            model.SourceWarehouseId != Guid.Empty)
        {
            result.Add(nameof(model.SourceWarehouseId), "Source and target warehouses must be different.");
        }

        return result;
    }

    public ValidationResult Validate(CreatePurchaseRequestDto model)
    {
        return ValidateCommon(model.ProductId, model.TargetWarehouseId, model.RequestedQuantity, model.Note);
    }

    private static ValidationResult ValidateCommon(
        Guid productId,
        Guid targetWarehouseId,
        decimal requestedQuantity,
        string? note)
    {
        var result = new ValidationResult();

        if (productId == Guid.Empty)
        {
            result.Add("ProductId", "ProductId is required.");
        }

        if (targetWarehouseId == Guid.Empty)
        {
            result.Add("TargetWarehouseId", "TargetWarehouseId is required.");
        }

        if (requestedQuantity <= 0)
        {
            result.Add("RequestedQuantity", "RequestedQuantity must be greater than zero.");
        }

        if (!string.IsNullOrWhiteSpace(note) && note.Length > 1000)
        {
            result.Add("Note", "Note cannot exceed 1000 characters.");
        }

        return result;
    }
}
