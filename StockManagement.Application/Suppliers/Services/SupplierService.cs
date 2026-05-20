using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Suppliers.Dtos;
using StockManagement.Application.Suppliers.Validators;
using StockManagement.Domain.Entities.Suppliers;

namespace StockManagement.Application.Suppliers.Services;

public sealed class SupplierService : ISupplierService
{
    private readonly ISupplierRepository _supplierRepository;
    private readonly SupplierUpsertDtoValidator _validator;

    public SupplierService(ISupplierRepository supplierRepository, SupplierUpsertDtoValidator validator)
    {
        _supplierRepository = supplierRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<SupplierDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var suppliers = await _supplierRepository.GetAllAsync(cancellationToken);
        return suppliers.Select(Map).ToArray();
    }

    public async Task<ServiceResult<SupplierDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id, cancellationToken);

        return supplier is null
            ? ServiceResult<SupplierDto>.Failure(NotFound("Supplier was not found."))
            : ServiceResult<SupplierDto>.Success(Map(supplier));
    }

    public async Task<ServiceResult<SupplierDto>> CreateAsync(SupplierUpsertDto request, CancellationToken cancellationToken = default)
    {
        var validationErrors = await ValidateAsync(request, null, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<SupplierDto>.Failure(validationErrors);
        }

        var supplier = new Supplier
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            ContactPerson = Normalize(request.ContactPerson),
            Phone = Normalize(request.Phone),
            Email = Normalize(request.Email),
            TaxNumber = Normalize(request.TaxNumber),
            Address = Normalize(request.Address),
            Notes = Normalize(request.Notes),
            IsActive = request.IsActive
        };

        await _supplierRepository.AddAsync(supplier, cancellationToken);
        await _supplierRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<SupplierDto>.Success(Map(supplier));
    }

    public async Task<ServiceResult<SupplierDto>> UpdateAsync(Guid id, SupplierUpsertDto request, CancellationToken cancellationToken = default)
    {
        var supplier = await _supplierRepository.GetByIdAsync(id, cancellationToken);
        if (supplier is null)
        {
            return ServiceResult<SupplierDto>.Failure(NotFound("Supplier was not found."));
        }

        var validationErrors = await ValidateAsync(request, id, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<SupplierDto>.Failure(validationErrors);
        }

        supplier.Name = request.Name.Trim();
        supplier.ContactPerson = Normalize(request.ContactPerson);
        supplier.Phone = Normalize(request.Phone);
        supplier.Email = Normalize(request.Email);
        supplier.TaxNumber = Normalize(request.TaxNumber);
        supplier.Address = Normalize(request.Address);
        supplier.Notes = Normalize(request.Notes);
        supplier.IsActive = request.IsActive;
        supplier.ModifiedOnUtc = DateTime.UtcNow;

        await _supplierRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<SupplierDto>.Success(Map(supplier));
    }

    private async Task<IReadOnlyCollection<ServiceError>> ValidateAsync(
        SupplierUpsertDto request,
        Guid? excludedId,
        CancellationToken cancellationToken)
    {
        var errors = _validator.Validate(request).Errors.Select(error => new ServiceError
        {
            Type = ErrorType.Validation,
            Field = error.Field,
            Message = error.Message
        }).ToList();

        if (!string.IsNullOrWhiteSpace(request.Name) &&
            await _supplierRepository.ExistsByNameAsync(request.Name.Trim(), excludedId, cancellationToken))
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Conflict,
                Field = nameof(request.Name),
                Message = "A supplier with the same name already exists."
            });
        }

        return errors;
    }

    private static SupplierDto Map(Supplier supplier) => new()
    {
        Id = supplier.Id,
        Name = supplier.Name,
        ContactPerson = supplier.ContactPerson,
        Phone = supplier.Phone,
        Email = supplier.Email,
        TaxNumber = supplier.TaxNumber,
        Address = supplier.Address,
        Notes = supplier.Notes,
        IsActive = supplier.IsActive,
        CreatedOnUtc = supplier.CreatedOnUtc
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ServiceError NotFound(string message) => new()
    {
        Type = ErrorType.NotFound,
        Message = message
    };
}
