namespace StockManagement.Application.Common.Results;

public sealed class ServiceResult<T> : ServiceResult
{
    public T? Value { get; private init; }

    public static ServiceResult<T> Success(T value) => new()
    {
        Value = value
    };

    public new static ServiceResult<T> Failure(params IEnumerable<ServiceError>[] errors)
    {
        var result = new ServiceResult<T>();

        foreach (var errorSet in errors)
        {
            result.ErrorsInternal.AddRange(errorSet);
        }

        return result;
    }

    public new static ServiceResult<T> Failure(ServiceError error) => Failure([error]);
}
