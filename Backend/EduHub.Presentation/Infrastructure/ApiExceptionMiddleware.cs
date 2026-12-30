using System.Text.Json;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Converts Business/Data exceptions into clean JSON HTTP error responses
/// without leaking stack traces or internal database details.
/// </summary>
public class ApiExceptionMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ApiExceptionMiddleware> _logger;

    public ApiExceptionMiddleware(RequestDelegate next, ILogger<ApiExceptionMiddleware> logger)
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
        catch (Exception exception)
        {
            if (context.Response.HasStarted)
            {
                throw;
            }

            (int statusCode, string message) = MapException(exception);
            if (statusCode == StatusCodes.Status500InternalServerError)
            {
                string correlationId = context.Items.TryGetValue(RequestLoggingMiddleware.CorrelationIdItemKey, out object? value)
                    ? value?.ToString() ?? context.TraceIdentifier
                    : context.TraceIdentifier;

                _logger.LogError(exception,
                    "Unhandled exception while processing {Method} {Path} (CorrelationId={CorrelationId})",
                    context.Request.Method, context.Request.Path, correlationId);
            }

            context.Response.Clear();
            context.Response.StatusCode = statusCode;
            context.Response.ContentType = "application/json";

            string payload = JsonSerializer.Serialize(new { error = message });
            await context.Response.WriteAsync(payload);
        }
    }

    private static (int StatusCode, string Message) MapException(Exception exception)
    {
        return exception switch
        {
            ArgumentException arg => (StatusCodes.Status400BadRequest, arg.Message),
            FormatException format => (StatusCodes.Status400BadRequest, format.Message),
            UnauthorizedAccessException unauthorized => (StatusCodes.Status403Forbidden, unauthorized.Message),
            KeyNotFoundException notFound => (StatusCodes.Status404NotFound, notFound.Message),
            InvalidOperationException conflict => (StatusCodes.Status409Conflict, conflict.Message),
            OperationCanceledException => (StatusCodes.Status499ClientClosedRequest, "The request was cancelled."),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected server error occurred.")
        };
    }
}
