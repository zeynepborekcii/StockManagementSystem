using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Categories.Dtos;
using StockManagement.Application.Categories.Validators;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;
using StockManagement.Domain.Entities.Categories;

namespace StockManagement.Application.Categories.Services;

public sealed class CategoryService : ICategoryService
{
    private readonly ICategoryRepository _categoryRepository;
    private readonly CategoryUpsertDtoValidator _validator;

    public CategoryService(ICategoryRepository categoryRepository, CategoryUpsertDtoValidator validator)
    {
        _categoryRepository = categoryRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<CategoryDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllAsync(cancellationToken);
        return categories.Select(Map).ToArray();
    }

    public async Task<IReadOnlyCollection<CategoryDto>> GetAllAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var categories = await _categoryRepository.GetAllAsync(scope, cancellationToken);
        return categories.Select(Map).ToArray();
    }

    public async Task<ServiceResult<CategoryDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);

        return category is null
            ? ServiceResult<CategoryDto>.Failure(NotFound("Category was not found."))
            : ServiceResult<CategoryDto>.Success(Map(category));
    }

    public async Task<ServiceResult<CategoryDto>> CreateAsync(CategoryUpsertDto request, CancellationToken cancellationToken = default)
    {
        var validationErrors = Validate(request);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<CategoryDto>.Failure(validationErrors);
        }

        if (await _categoryRepository.ExistsByNameAsync(request.Name.Trim(), null, cancellationToken))
        {
            return ServiceResult<CategoryDto>.Failure(Conflict("A category with the same name already exists.", nameof(request.Name)));
        }

        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Description = Normalize(request.Description),
            VatRate = request.VatRate,
            IsActive = request.IsActive
        };

        await _categoryRepository.AddAsync(category, cancellationToken);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<CategoryDto>.Success(Map(category));
    }

    public async Task<ServiceResult<CategoryDto>> UpdateAsync(Guid id, CategoryUpsertDto request, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult<CategoryDto>.Failure(NotFound("Category was not found."));
        }

        var validationErrors = Validate(request);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<CategoryDto>.Failure(validationErrors);
        }

        if (await _categoryRepository.ExistsByNameAsync(request.Name.Trim(), id, cancellationToken))
        {
            return ServiceResult<CategoryDto>.Failure(Conflict("A category with the same name already exists.", nameof(request.Name)));
        }

        category.Name = request.Name.Trim();
        category.Description = Normalize(request.Description);
        category.VatRate = request.VatRate;
        category.IsActive = request.IsActive;
        category.ModifiedOnUtc = DateTime.UtcNow;

        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<CategoryDto>.Success(Map(category));
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _categoryRepository.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return ServiceResult.Failure(NotFound("Category was not found."));
        }

        await _categoryRepository.DeleteAsync(category, cancellationToken);
        await _categoryRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private IReadOnlyCollection<ServiceError> Validate(CategoryUpsertDto request) =>
        _validator.Validate(request).Errors.Select(error => new ServiceError
        {
            Type = ErrorType.Validation,
            Field = error.Field,
            Message = error.Message
        }).ToArray();

    private static CategoryDto Map(Category category) => new()
    {
        Id = category.Id,
        Name = category.Name,
        Description = category.Description,
        VatRate = category.VatRate,
        IsActive = category.IsActive
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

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
