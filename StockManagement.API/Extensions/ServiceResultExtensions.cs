using Microsoft.AspNetCore.Mvc;
using StockManagement.Application.Common.Results;

namespace StockManagement.API.Extensions;

public static class ServiceResultExtensions
{
    public static ActionResult ToActionResult(this ControllerBase controller, ServiceResult result)
    {
        if (result.IsSuccess)
        {
            return controller.NoContent();
        }

        return CreateErrorResult(controller, result.Errors);
    }

    public static ActionResult ToActionResult<T>(this ControllerBase controller, ServiceResult<T> result)
    {
        if (result.IsSuccess)
        {
            return controller.Ok(result.Value);
        }

        return CreateErrorResult(controller, result.Errors);
    }

    private static ActionResult CreateErrorResult(ControllerBase controller, IReadOnlyCollection<ServiceError> errors)
    {
        var firstError = errors.First();

        return firstError.Type switch
        {
            ErrorType.Validation => controller.BadRequest(new
            {
                Errors = errors.Select(error => new
                {
                    error.Field,
                    error.Message
                })
            }),
            ErrorType.NotFound => controller.NotFound(new
            {
                Message = firstError.Message
            }),
            ErrorType.Conflict => controller.Conflict(new
            {
                Errors = errors.Select(error => new
                {
                    error.Field,
                    error.Message
                })
            }),
            _ => controller.BadRequest()
        };
    }
}
