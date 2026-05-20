using StockManagement.Application.Common.Validation;
using StockManagement.Application.StockMovements.Dtos;

namespace StockManagement.Application.StockMovements.Validators;

public sealed class StockOperationDtoValidator : IValidator<StockOperationDto>
{
    public ValidationResult Validate(StockOperationDto model)
    {
        var result = new ValidationResult();

        var lines = GetLines(model);

        if (lines.Count == 0)
        {
            result.Add(nameof(model.ProductId), "ProductId is required.");
        }

        if (lines.Count == 0 && model.WarehouseId == Guid.Empty)
        {
            result.Add(nameof(model.WarehouseId), "WarehouseId is required.");
        }

        for (var index = 0; index < lines.Count; index++)
        {
            var line = lines[index];

            if (line.WarehouseId == Guid.Empty && model.WarehouseId == Guid.Empty)
            {
                result.Add($"{nameof(model.Lines)}[{index}].{nameof(line.WarehouseId)}", "WarehouseId is required.");
            }

            if (line.ProductId == Guid.Empty)
            {
                result.Add($"{nameof(model.Lines)}[{index}].{nameof(line.ProductId)}", "ProductId is required.");
            }

            if (line.Quantity <= 0)
            {
                result.Add($"{nameof(model.Lines)}[{index}].{nameof(line.Quantity)}", "Quantity must be greater than zero.");
            }
        }

        if (!string.IsNullOrWhiteSpace(model.Description) && model.Description.Length > 500)
        {
            result.Add(nameof(model.Description), "Description cannot exceed 500 characters.");
        }

        return result;
    }

    private static IReadOnlyList<StockOperationLineDto> GetLines(StockOperationDto model)
    {
        if (model.Lines.Count > 0)
        {
            return model.Lines.ToArray();
        }

        return model.ProductId == Guid.Empty && model.Quantity <= 0
            ? []
            :
            [
                new StockOperationLineDto
                {
                    WarehouseId = model.WarehouseId,
                    ProductId = model.ProductId,
                    Quantity = model.Quantity
                }
            ];
    }
}
