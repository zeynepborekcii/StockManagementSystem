using StockManagement.Application.Common.Validation;
using StockManagement.Application.Products.Dtos;

namespace StockManagement.Application.Products.Validators;

public sealed class ProductUpsertDtoValidator : IValidator<ProductUpsertDto>
{
    public ValidationResult Validate(ProductUpsertDto model)
    {
        var result = new ValidationResult();

        if (string.IsNullOrWhiteSpace(model.Name))
        {
            result.Add(nameof(model.Name), "Name is required.");
        }
        else if (model.Name.Length > 200)
        {
            result.Add(nameof(model.Name), "Name cannot exceed 200 characters.");
        }

        if (model.CategoryId == Guid.Empty)
        {
            result.Add(nameof(model.CategoryId), "CategoryId is required.");
        }

        if (string.IsNullOrWhiteSpace(model.SKU))
        {
            result.Add(nameof(model.SKU), "SKU is required.");
        }
        else if (model.SKU.Length > 100)
        {
            result.Add(nameof(model.SKU), "SKU cannot exceed 100 characters.");
        }

        if (!string.IsNullOrWhiteSpace(model.Barcode) && model.Barcode.Length > 100)
        {
            result.Add(nameof(model.Barcode), "Barcode cannot exceed 100 characters.");
        }

        if (model.CriticalStockLevel < 0)
        {
            result.Add(nameof(model.CriticalStockLevel), "CriticalStockLevel cannot be negative.");
        }

        if (model.UnitPrice < 0)
        {
            result.Add(nameof(model.UnitPrice), "UnitPrice cannot be negative.");
        }

        ValidateOptionalMaxLength(model.Description, nameof(model.Description), 1000, result);
        ValidateOptionalMaxLength(model.Brand, nameof(model.Brand), 100, result);
        ValidateOptionalMaxLength(model.Color, nameof(model.Color), 100, result);
        ValidateOptionalMaxLength(model.Size, nameof(model.Size), 100, result);
        ValidateOptionalMaxLength(model.Dimension, nameof(model.Dimension), 100, result);
        ValidateOptionalMaxLength(model.ImageUrl, nameof(model.ImageUrl), 1000, result);
        ValidateOptionalMaxLength(model.Note, nameof(model.Note), 1000, result);

        if (!string.IsNullOrWhiteSpace(model.ImageUrl) && !IsHttpUrl(model.ImageUrl))
        {
            result.Add(nameof(model.ImageUrl), "Image URL must start with http:// or https://.");
        }

        return result;
    }

    private static void ValidateOptionalMaxLength(string? value, string field, int maxLength, ValidationResult result)
    {
        if (!string.IsNullOrWhiteSpace(value) && value.Length > maxLength)
        {
            result.Add(field, $"{field} cannot exceed {maxLength} characters.");
        }
    }

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);
}
