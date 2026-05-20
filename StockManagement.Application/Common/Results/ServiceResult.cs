namespace StockManagement.Application.Common.Results;

public class ServiceResult
{
    protected readonly List<ServiceError> ErrorsInternal = [];

    public bool IsSuccess => ErrorsInternal.Count == 0;

    public IReadOnlyCollection<ServiceError> Errors => ErrorsInternal;

    public static ServiceResult Success() => new();

    public static ServiceResult Failure(params IEnumerable<ServiceError>[] errors)
    {
        var result = new ServiceResult();

        foreach (var errorSet in errors)
        {
            result.ErrorsInternal.AddRange(errorSet);
        }

        return result;
    }

    public static ServiceResult Failure(ServiceError error) => Failure([error]);
}
