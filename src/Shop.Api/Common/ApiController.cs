using Microsoft.AspNetCore.Mvc;
using Shop.Application.Common;

namespace Shop.Api.Common;

[ApiController]
public abstract class ApiController : ControllerBase
{
    protected ActionResult HandleResult<T>(Result<T> result)
    {
        if (result.IsSuccess)
        {
            return Ok(new ApiResponse<T>(true, result.Value));
        }

        return MapErrorToResponse(result.Error);
    }

    protected ActionResult HandleResult(Result result)
    {
        if (result.IsSuccess)
        {
            return Ok(new ApiResponse<object?>(true, null));
        }

        return MapErrorToResponse(result.Error);
    }

    private ActionResult MapErrorToResponse(Error error)
    {
        var statusCode = error.Type switch
        {
            ErrorType.Validation => StatusCodes.Status400BadRequest,
            ErrorType.NotFound => StatusCodes.Status404NotFound,
            ErrorType.Conflict => StatusCodes.Status409Conflict,
            ErrorType.Unauthorized => StatusCodes.Status401Unauthorized,
            ErrorType.Forbidden => StatusCodes.Status403Forbidden,
            _ => StatusCodes.Status500InternalServerError
        };

        var problemDetails = new ProblemDetails
        {
            Status = statusCode,
            Title = error.Code,
            Detail = error.Description,
            Instance = HttpContext.Request.Path
        };

        return StatusCode(statusCode, problemDetails);
    }
}

public record ApiResponse<T>(bool IsSuccess, T? Data, string? Message = null);
