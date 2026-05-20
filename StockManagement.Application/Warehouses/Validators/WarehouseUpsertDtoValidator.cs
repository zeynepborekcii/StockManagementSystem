using StockManagement.Application.Common.Validation;
using StockManagement.Application.Warehouses.Dtos;

namespace StockManagement.Application.Warehouses.Validators;

public sealed class WarehouseUpsertDtoValidator : IValidator<WarehouseUpsertDto>
{
    public ValidationResult Validate(WarehouseUpsertDto model)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(model.Name))
        {
            result.Add(nameof(model.Name), "Name is required.");
        }
        else if (model.Name.Length > 150)
        {
            result.Add(nameof(model.Name), "Name cannot exceed 150 characters.");
        }

        if (string.IsNullOrWhiteSpace(model.Code))
        {
            result.Add(nameof(model.Code), "Code is required.");
        }
        else if (model.Code.Length > 50)
        {
            result.Add(nameof(model.Code), "Code cannot exceed 50 characters.");
        }

        if (!string.IsNullOrWhiteSpace(model.Description) && model.Description.Length > 500)
        {
            result.Add(nameof(model.Description), "Description cannot exceed 500 characters.");
        }

        if (!string.IsNullOrWhiteSpace(model.Address) && model.Address.Length > 500)
        {
            result.Add(nameof(model.Address), "Address cannot exceed 500 characters.");
        }

        return result;
    }
}
