using StockManagement.Application.Common.Validation;
using StockManagement.Application.Suppliers.Dtos;

namespace StockManagement.Application.Suppliers.Validators;

public sealed class SupplierUpsertDtoValidator : IValidator<SupplierUpsertDto>
{
    public ValidationResult Validate(SupplierUpsertDto model)
    {
        var result = new ValidationResult();

        ValidateRequiredMaxLength(model.Name, nameof(model.Name), 200, result);
        ValidateOptionalMaxLength(model.ContactPerson, nameof(model.ContactPerson), 150, result);
        ValidateOptionalMaxLength(model.Phone, nameof(model.Phone), 50, result);
        ValidateOptionalMaxLength(model.Email, nameof(model.Email), 256, result);
        ValidateOptionalMaxLength(model.TaxNumber, nameof(model.TaxNumber), 50, result);
        ValidateOptionalMaxLength(model.Address, nameof(model.Address), 500, result);
        ValidateOptionalMaxLength(model.Notes, nameof(model.Notes), 1000, result);

        return result;
    }

    private static void ValidateRequiredMaxLength(string? value, string field, int maxLength, ValidationResult result)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            result.Add(field, $"{field} is required.");
        }
        else if (value.Length > maxLength)
        {
            result.Add(field, $"{field} cannot exceed {maxLength} characters.");
        }
    }

    private static void ValidateOptionalMaxLength(string? value, string field, int maxLength, ValidationResult result)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length > maxLength)
        {
            result.Add(field, $"{field} cannot exceed {maxLength} characters.");
        }
    }
}
