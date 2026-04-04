using System.Net;
using System.Text.Json;

namespace SynonymsSearchTool.Api.Middleware;

/// <summary>
/// Central JSON error envelope for unhandled exceptions; maps common exception types to HTTP status and log levels.
/// </summary>
public sealed class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next ?? throw new ArgumentNullException(nameof(next));
        _logger = logger ?? throw new ArgumentNullException(nameof(logger));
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

    private Task HandleExceptionAsync(HttpContext context, Exception exception)
    {
        var (statusCode, code, message, logLevel) = exception switch
        {
            ArgumentException => (HttpStatusCode.BadRequest, "bad_request", exception.Message, LogLevel.Warning),
            KeyNotFoundException => (HttpStatusCode.NotFound, "not_found", exception.Message, LogLevel.Warning),
            _ => (HttpStatusCode.InternalServerError, "internal_error", "An unexpected error occurred.", LogLevel.Error)
        };

        if (logLevel == LogLevel.Error)
        {
            _logger.LogError(exception, "Unhandled exception occurred.");
        }
        else
        {
            _logger.LogWarning(exception, "Client error occurred.");
        }

        context.Response.ContentType = "application/json";
        context.Response.StatusCode = (int)statusCode;

        var payload = JsonSerializer.Serialize(new { code, message });
        return context.Response.WriteAsync(payload);
    }
}
