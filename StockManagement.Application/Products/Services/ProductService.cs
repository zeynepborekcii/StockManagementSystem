using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Security;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Products.Dtos;
using StockManagement.Application.Products.Validators;
using StockManagement.Domain.Entities.Products;

namespace StockManagement.Application.Products.Services;

public sealed class ProductService : IProductService
{
    private const string UploadedImageSource = "Uploaded";
    private const string ExternalImageSource = "External";

    private readonly IProductRepository _productRepository;
    private readonly ICategoryRepository _categoryRepository;
    private readonly ProductUpsertDtoValidator _validator;

    public ProductService(
        IProductRepository productRepository,
        ICategoryRepository categoryRepository,
        ProductUpsertDtoValidator validator)
    {
        _productRepository = productRepository;
        _categoryRepository = categoryRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<ProductDto>> GetAllAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var products = await _productRepository.GetAllAsync(scope, cancellationToken);
        return products.Select(Map).ToArray();
    }

    public async Task<ServiceResult<ProductDto>> GetByIdAsync(
        Guid id,
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, scope, cancellationToken);

        return product is null
            ? ServiceResult<ProductDto>.Failure(NotFound("Product was not found."))
            : ServiceResult<ProductDto>.Success(Map(product));
    }

    public async Task<ServiceResult<ProductDto>> CreateAsync(ProductUpsertDto request, CancellationToken cancellationToken = default)
    {
        var validationErrors = await ValidateAsync(request, null, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<ProductDto>.Failure(validationErrors);
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            CategoryId = request.CategoryId,
            SKU = request.SKU.Trim(),
            CriticalStockLevel = request.CriticalStockLevel,
            UnitPrice = request.UnitPrice,
            IsActive = request.IsActive,
            Barcode = Normalize(request.Barcode),
            Description = Normalize(request.Description),
            Brand = Normalize(request.Brand),
            Color = Normalize(request.Color),
            Size = Normalize(request.Size),
            Dimension = Normalize(request.Dimension),
            ImageUrl = Normalize(request.ImageUrl),
            ImageSource = Normalize(request.ImageUrl) is null ? null : ExternalImageSource,
            ImageFileName = null,
            Note = Normalize(request.Note)
        };

        await _productRepository.AddAsync(product, cancellationToken);
        await _productRepository.SaveChangesAsync(cancellationToken);

        product.Category = await _categoryRepository.GetByIdAsync(product.CategoryId, cancellationToken);

        return ServiceResult<ProductDto>.Success(Map(product));
    }

    public async Task<ServiceResult<ProductDto>> UpdateAsync(Guid id, ProductUpsertDto request, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return ServiceResult<ProductDto>.Failure(NotFound("Product was not found."));
        }

        var validationErrors = await ValidateAsync(request, id, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<ProductDto>.Failure(validationErrors);
        }

        product.Name = request.Name.Trim();
        product.CategoryId = request.CategoryId;
        product.SKU = request.SKU.Trim();
        product.CriticalStockLevel = request.CriticalStockLevel;
        product.UnitPrice = request.UnitPrice;
        product.IsActive = request.IsActive;
        product.Barcode = Normalize(request.Barcode);
        product.Description = Normalize(request.Description);
        product.Brand = Normalize(request.Brand);
        product.Color = Normalize(request.Color);
        product.Size = Normalize(request.Size);
        product.Dimension = Normalize(request.Dimension);
        var normalizedImageUrl = Normalize(request.ImageUrl);
        var shouldReplaceImageMetadata = !string.Equals(product.ImageUrl, normalizedImageUrl, StringComparison.Ordinal);
        product.ImageUrl = normalizedImageUrl;
        if (shouldReplaceImageMetadata)
        {
            product.ImageSource = normalizedImageUrl is null ? null : ExternalImageSource;
            product.ImageFileName = null;
        }
        product.Note = Normalize(request.Note);
        product.ModifiedOnUtc = DateTime.UtcNow;

        await _productRepository.SaveChangesAsync(cancellationToken);

        product.Category = await _categoryRepository.GetByIdAsync(product.CategoryId, cancellationToken);

        return ServiceResult<ProductDto>.Success(Map(product));
    }

    public async Task<ServiceResult<ProductImageUpdateResultDto>> UpdateImageAsync(
        Guid id,
        string imageUrl,
        string imageSource,
        string imageFileName,
        CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return ServiceResult<ProductImageUpdateResultDto>.Failure(NotFound("Product was not found."));
        }

        if (!IsHttpUrl(imageUrl))
        {
            return ServiceResult<ProductImageUpdateResultDto>.Failure(new ServiceError
            {
                Type = ErrorType.Validation,
                Field = nameof(imageUrl),
                Message = "Image URL must start with http:// or https://."
            });
        }

        var previousImageSource = product.ImageSource;
        var previousImageFileName = product.ImageFileName;

        product.ImageUrl = imageUrl.Trim();
        product.ImageSource = Normalize(imageSource);
        product.ImageFileName = Normalize(imageFileName);
        product.ModifiedOnUtc = DateTime.UtcNow;

        await _productRepository.SaveChangesAsync(cancellationToken);

        product.Category = await _categoryRepository.GetByIdAsync(product.CategoryId, cancellationToken);

        return ServiceResult<ProductImageUpdateResultDto>.Success(new ProductImageUpdateResultDto
        {
            Product = Map(product),
            PreviousImageSource = previousImageSource,
            PreviousImageFileName = previousImageFileName
        });
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _productRepository.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return ServiceResult.Failure(NotFound("Product was not found."));
        }

        await _productRepository.DeleteAsync(product, cancellationToken);
        await _productRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private async Task<IReadOnlyCollection<ServiceError>> ValidateAsync(
        ProductUpsertDto request,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var errors = _validator.Validate(request).Errors.Select(error => new ServiceError
        {
            Type = ErrorType.Validation,
            Field = error.Field,
            Message = error.Message
        }).ToList();

        if (request.CategoryId != Guid.Empty &&
            await _categoryRepository.GetByIdAsync(request.CategoryId, cancellationToken) is null)
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Validation,
                Field = nameof(request.CategoryId),
                Message = "Category was not found."
            });
        }

        if (!string.IsNullOrWhiteSpace(request.SKU) &&
            await _productRepository.ExistsBySkuAsync(request.SKU.Trim(), excludedId, cancellationToken))
        {
            errors.Add(Conflict("A product with the same SKU already exists.", nameof(request.SKU)));
        }

        if (!string.IsNullOrWhiteSpace(request.Barcode) &&
            await _productRepository.ExistsByBarcodeAsync(request.Barcode.Trim(), excludedId, cancellationToken))
        {
            errors.Add(Conflict("A product with the same barcode already exists.", nameof(request.Barcode)));
        }

        return errors;
    }

    private static ProductDto Map(Product product) => new()
    {
        Id = product.Id,
        Name = product.Name,
        CategoryId = product.CategoryId,
        CategoryName = product.Category?.Name,
        SKU = product.SKU,
        Barcode = product.Barcode,
        Description = product.Description,
        Brand = product.Brand,
        Color = product.Color,
        Size = product.Size,
        Dimension = product.Dimension,
        CriticalStockLevel = product.CriticalStockLevel,
        UnitPrice = product.UnitPrice,
        VatRate = product.Category?.VatRate ?? 0m,
        IsActive = product.IsActive,
        ImageUrl = product.ImageUrl,
        ImageSource = product.ImageSource,
        ImageFileName = product.ImageFileName,
        Note = product.Note
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static bool IsHttpUrl(string value) =>
        Uri.TryCreate(value.Trim(), UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps);

    private static ServiceError NotFound(string message) => new()
    {
        Type = ErrorType.NotFound,
        Message = message
    };

    private static ServiceError Conflict(string message, string field) => new()
    {
        Type = ErrorType.Conflict,
        Field = field,
        Message = message
    };
}
