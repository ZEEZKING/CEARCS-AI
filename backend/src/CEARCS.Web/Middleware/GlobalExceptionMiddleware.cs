using FluentValidation;
using System.Net;
using System.Text.Json;

namespace CEARCS.Web.Middleware;

/// <summary>
/// Catches all unhandled exceptions and returns a consistent JSON error envelope.
/// Format: { success, message, traceId, [errors] }
/// </summary>
public class GlobalExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<GlobalExceptionMiddleware> _logger;

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public GlobalExceptionMiddleware(RequestDelegate next, ILogger<GlobalExceptionMiddleware> logger)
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
        var traceId = context.TraceIdentifier;
        HttpStatusCode statusCode;
        string message;
        string[]? errors = null;

        switch (exception)
        {
            case ValidationException validationEx:
                statusCode = HttpStatusCode.BadRequest;
                message = "One or more validation errors occurred.";
                errors = validationEx.Errors.Select(e => e.ErrorMessage).ToArray();
                _logger.LogWarning("Validation failure. TraceId={TraceId}", traceId);
                break;

            case UnauthorizedAccessException:
                statusCode = HttpStatusCode.Unauthorized;
                message = exception.Message;
                _logger.LogWarning("Unauthorized access. TraceId={TraceId}", traceId);
                break;

            case KeyNotFoundException:
                statusCode = HttpStatusCode.NotFound;
                message = exception.Message;
                _logger.LogWarning("Resource not found. TraceId={TraceId} Message={Message}", traceId, exception.Message);
                break;

            case InvalidOperationException:
                statusCode = HttpStatusCode.BadRequest;
                message = exception.Message;
                _logger.LogWarning("Invalid operation. TraceId={TraceId} Message={Message}", traceId, exception.Message);
                break;

            default:
                statusCode = HttpStatusCode.InternalServerError;
                message = "An unexpected error occurred. Please try again later.";
                _logger.LogError(exception, "Unhandled exception. TraceId={TraceId}", traceId);
                break;
        }

        context.Response.StatusCode = (int)statusCode;
        context.Response.ContentType = "application/json";

        var body = new ErrorResponse(false, message, traceId, errors);
        await context.Response.WriteAsync(JsonSerializer.Serialize(body, JsonOptions));
    }
}

public record ErrorResponse(
    bool Success,
    string Message,
    string TraceId,
    string[]? Errors = null);
