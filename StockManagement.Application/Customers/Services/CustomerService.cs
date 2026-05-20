using StockManagement.Application.Abstractions.Persistence;
using StockManagement.Application.Common.Results;
using StockManagement.Application.Customers.Dtos;
using StockManagement.Application.Customers.Validators;
using StockManagement.Domain.Entities.Customers;

namespace StockManagement.Application.Customers.Services;

public sealed class CustomerService : ICustomerService
{
    private readonly ICustomerRepository _customerRepository;
    private readonly CustomerUpsertDtoValidator _validator;

    public CustomerService(ICustomerRepository customerRepository, CustomerUpsertDtoValidator validator)
    {
        _customerRepository = customerRepository;
        _validator = validator;
    }

    public async Task<IReadOnlyCollection<CustomerDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var customers = await _customerRepository.GetAllAsync(cancellationToken);
        return customers.Select(Map).ToArray();
    }

    public async Task<ServiceResult<CustomerDto>> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken);

        return customer is null
            ? ServiceResult<CustomerDto>.Failure(NotFound("Customer was not found."))
            : ServiceResult<CustomerDto>.Success(Map(customer));
    }

    public async Task<ServiceResult<CustomerDto>> CreateAsync(CustomerUpsertDto request, CancellationToken cancellationToken = default)
    {
        var validationErrors = await ValidateAsync(request, null, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<CustomerDto>.Failure(validationErrors);
        }

        var customer = new Customer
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

        await _customerRepository.AddAsync(customer, cancellationToken);
        await _customerRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<CustomerDto>.Success(Map(customer));
    }

    public async Task<ServiceResult<CustomerDto>> UpdateAsync(Guid id, CustomerUpsertDto request, CancellationToken cancellationToken = default)
    {
        var customer = await _customerRepository.GetByIdAsync(id, cancellationToken);
        if (customer is null)
        {
            return ServiceResult<CustomerDto>.Failure(NotFound("Customer was not found."));
        }

        var validationErrors = await ValidateAsync(request, id, cancellationToken);
        if (validationErrors.Count > 0)
        {
            return ServiceResult<CustomerDto>.Failure(validationErrors);
        }

        customer.Name = request.Name.Trim();
        customer.ContactPerson = Normalize(request.ContactPerson);
        customer.Phone = Normalize(request.Phone);
        customer.Email = Normalize(request.Email);
        customer.TaxNumber = Normalize(request.TaxNumber);
        customer.Address = Normalize(request.Address);
        customer.Notes = Normalize(request.Notes);
        customer.IsActive = request.IsActive;
        customer.ModifiedOnUtc = DateTime.UtcNow;

        await _customerRepository.SaveChangesAsync(cancellationToken);

        return ServiceResult<CustomerDto>.Success(Map(customer));
    }

    private async Task<IReadOnlyCollection<ServiceError>> ValidateAsync(
        CustomerUpsertDto request,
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
            await _customerRepository.ExistsByNameAsync(request.Name.Trim(), excludedId, cancellationToken))
        {
            errors.Add(new ServiceError
            {
                Type = ErrorType.Conflict,
                Field = nameof(request.Name),
                Message = "A customer with the same name already exists."
            });
        }

        return errors;
    }

    private static CustomerDto Map(Customer customer) => new()
    {
        Id = customer.Id,
        Name = customer.Name,
        ContactPerson = customer.ContactPerson,
        Phone = customer.Phone,
        Email = customer.Email,
        TaxNumber = customer.TaxNumber,
        Address = customer.Address,
        Notes = customer.Notes,
        IsActive = customer.IsActive,
        CreatedOnUtc = customer.CreatedOnUtc
    };

    private static string? Normalize(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    private static ServiceError NotFound(string message) => new()
    {
        Type = ErrorType.NotFound,
        Message = message
    };
}
