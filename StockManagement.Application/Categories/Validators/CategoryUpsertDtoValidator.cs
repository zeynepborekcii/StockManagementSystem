using StockManagement.Application.Categories.Dtos;
using StockManagement.Application.Common.Validation;

namespace StockManagement.Application.Categories.Validators;

public sealed class CategoryUpsertDtoValidator : IValidator<CategoryUpsertDto>
{
    public ValidationResult Validate(CategoryUpsertDto model)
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

        if (!string.IsNullOrWhiteSpace(model.Description) && model.Description.Length > 500)
        {
            result.Add(nameof(model.Description), "Description cannot exceed 500 characters.");
        }

        if (model.VatRate < 0 || model.VatRate > 100)
        {
            result.Add(nameof(model.VatRate), "VatRate must be between 0 and 100.");
        }

        return result;
    }
}
