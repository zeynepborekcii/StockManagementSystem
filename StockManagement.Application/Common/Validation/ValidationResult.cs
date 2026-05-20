namespace StockManagement.Application.Common.Validation;

public sealed class ValidationResult
{
    private readonly List<ValidationError> _errors = [];

    public bool IsValid => _errors.Count == 0;

    public IReadOnlyCollection<ValidationError> Errors => _errors;

    public void Add(string field, string message)
    {
        _errors.Add(new ValidationError
        {
            Field = field,
            Message = message
        });
    }
}
