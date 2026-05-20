using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Common.Security;
using StockManagement.Application.Warehouses.Dtos;
using StockManagement.Application.Warehouses.Validators;
using StockManagement.Domain.Entities.Warehouses;

namespace StockManagement.Application.Warehouses.Services;

public sealed class WarehouseService : IWarehouseService
{
    private readonly IWarehouseRepository _warehouseRepository;
    private readonly WarehouseUpsertDtoValidator _validator;

    public WarehouseService(IWarehouseRepository warehouseRepository, WarehouseUpsertDtoValidator validator)
    {
        _warehouseRepository = warehouseRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<WarehouseDto>> GetAllAsync(
        OperationalAccessScope scope,
        CancellationToken cancellationToken = default)
    {
        var warehouses = await _warehouseRepository.GetAllAsync(scope, cancellationToken);
        return warehouses.Select(Map).ToArray();
    }

    public async Task<ServiceResult<WarehouseDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id, cancellationToken);

        return warehouse is null
            ? ServiceResult<WarehouseDto>.Failure(NotFound("Warehouse was not found."))
            : ServiceResult<WarehouseDto>.Success(Map(warehouse));
    }

    public async Task<ServiceResult<WarehouseDto>> CreateAsync(WarehouseUpsertDto request, CancellationToken cancellationToken = default)
    {
        var validationErrors = await ValidateAsync(request, null, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<WarehouseDto>.Failure(validationErrors);
        }

        var warehouse = new Warehouse
        {
            Id = Guid.NewGuid(),
            Name = request.Name.Trim(),
            Code = request.Code.Trim(),
            Description = Normalize(request.Description),
            Address = Normalize(request.Address),
            IsActive = request.IsActive
        };

        await _warehouseRepository.AddAsync(warehouse, cancellationToken);
        await _warehouseRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<WarehouseDto>.Success(Map(warehouse));
    }

    public async Task<ServiceResult<WarehouseDto>> UpdateAsync(Guid id, WarehouseUpsertDto request, CancellationToken cancellationToken = default)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id, cancellationToken);
        if (warehouse is null)
        {
            return ServiceResult<WarehouseDto>.Failure(NotFound("Warehouse was not found."));
        }

        var validationErrors = await ValidateAsync(request, id, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<WarehouseDto>.Failure(validationErrors);
        }

        warehouse.Name = request.Name.Trim();
        warehouse.Code = request.Code.Trim();
        warehouse.Description = Normalize(request.Description);
        warehouse.Address = Normalize(request.Address);
        warehouse.IsActive = request.IsActive;
        warehouse.ModifiedOnUtc = DateTime.UtcNow;

        await _warehouseRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<WarehouseDto>.Success(Map(warehouse));
    }

    public async Task<ServiceResult> DeleteAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var warehouse = await _warehouseRepository.GetByIdAsync(id, cancellationToken);
        if (warehouse is null)
        {
            return ServiceResult.Failure(NotFound("Warehouse was not found."));
        }

        await _warehouseRepository.DeleteAsync(warehouse, cancellationToken);
        await _warehouseRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult.Success();
    }

    private async Task<IReadOnlyCollection<ServiceError>> ValidateAsync(
        WarehouseUpsertDto request,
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
            await _warehouseRepository.ExistsByNameAsync(request.Name.Trim(), excludedId, cancellationToken))
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Conflict,
                Field = nameof(request.Name),
                Message = "A warehouse with the same name already exists."
            });
        }

        if (!string.IsNullOrWhiteSpace(request.Code) &&
            await _warehouseRepository.ExistsByCodeAsync(request.Code.Trim(), excludedId, cancellationToken))
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Conflict,
                Field = nameof(request.Code),
                Message = "A warehouse with the same code already exists."
            });
        }

        return errors;
    }

    private static WarehouseDto Map(Warehouse warehouse) => new()
    {
        Id = warehouse.Id,
        Name = warehouse.Name,
        Code = warehouse.Code,
        Description = warehouse.Description,
        Address = warehouse.Address,
        IsActive = warehouse.IsActive
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ServiceError NotFound(string message) => new()
    {
        Type = ErrorType.NotFound,
        Message = message
    };
}
