using System.Net;
using System.Text.Json;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Middlewares;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        context.Response.ContentType = "application/problem+json";

        switch (exception)
        {
            case ValidationException validationException:
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                _logger.LogWarning("Validation failure on {Path}: {Count} errors", context.Request.Path, validationException.Errors.Count());
                
                var errors = validationException.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(e => e.ErrorMessage).ToArray());

                var validationProblem = new ValidationProblemDetails(errors)
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation.Failed",
                    Detail = "یک یا چند خطای اعتبارسنجی در داده‌های ارسالی رخ داده است.",
                    Instance = context.Request.Path
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(validationProblem));
                break;

            case ArgumentException argumentException:
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                _logger.LogWarning("Invalid argument on {Path}: {Message}", context.Request.Path, argumentException.Message);
                
                var argumentProblem = new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Validation.InvalidArgument",
                    Detail = argumentException.Message,
                    Instance = context.Request.Path
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(argumentProblem));
                break;

            case KeyNotFoundException keyNotFoundException:
                context.Response.StatusCode = StatusCodes.Status404NotFound;
                _logger.LogWarning("Resource not found on {Path}: {Message}", context.Request.Path, keyNotFoundException.Message);
                
                var notFoundProblem = new ProblemDetails
                {
                    Status = StatusCodes.Status404NotFound,
                    Title = "Resource.NotFound",
                    Detail = keyNotFoundException.Message,
                    Instance = context.Request.Path
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(notFoundProblem));
                break;

            case UnauthorizedAccessException unauthorizedException:
                context.Response.StatusCode = StatusCodes.Status401Unauthorized;
                _logger.LogWarning("Unauthorized access on {Path}: {Message}", context.Request.Path, unauthorizedException.Message);
                
                var unauthorizedProblem = new ProblemDetails
                {
                    Status = StatusCodes.Status401Unauthorized,
                    Title = "Auth.Unauthorized",
                    Detail = "دسترسی به این منبع مجاز نمی‌باشد.",
                    Instance = context.Request.Path
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(unauthorizedProblem));
                break;

            case InvalidOperationException invalidOpException:
                context.Response.StatusCode = StatusCodes.Status400BadRequest;
                _logger.LogWarning("Invalid operation on {Path}: {Message}", context.Request.Path, invalidOpException.Message);
                
                var invalidOpProblem = new ProblemDetails
                {
                    Status = StatusCodes.Status400BadRequest,
                    Title = "Operation.Invalid",
                    Detail = invalidOpException.Message,
                    Instance = context.Request.Path
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(invalidOpProblem));
                break;

            default:
                context.Response.StatusCode = StatusCodes.Status500InternalServerError;
                _logger.LogError(exception, "An unhandled exception occurred during request processing: {Path}", context.Request.Path);
                
                var defaultProblem = new ProblemDetails
                {
                    Status = StatusCodes.Status500InternalServerError,
                    Title = "Server.InternalError",
                    Detail = "خطای غیرمنتظره‌ای در سرور رخ داده است.",
                    Instance = context.Request.Path
                };
                await context.Response.WriteAsync(JsonSerializer.Serialize(defaultProblem));
                break;
        }
    }
}
