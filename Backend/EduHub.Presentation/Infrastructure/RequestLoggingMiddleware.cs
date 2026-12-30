using System.Diagnostics;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Adds X-Correlation-Id, logs structured request metadata (never secrets/bodies),
/// and records live latency/status metrics in AppMonitoringMetrics.
/// </summary>
public class RequestLoggingMiddleware
{
    public const string CorrelationIdHeader = "X-Correlation-Id";
    public const string CorrelationIdItemKey = "CorrelationId";

    private readonly RequestDelegate _next;
    private readonly ILogger<RequestLoggingMiddleware> _logger;
    private readonly AppMonitoringMetrics _metrics;

    public RequestLoggingMiddleware(
        RequestDelegate next,
        ILogger<RequestLoggingMiddleware> logger,
        AppMonitoringMetrics metrics)
    {
        _next = next;
        _logger = logger;
        _metrics = metrics;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        string correlationId = context.Request.Headers.TryGetValue(CorrelationIdHeader, out var incoming)
                               && !string.IsNullOrWhiteSpace(incoming)
            ? incoming.ToString().Trim()
            : Guid.NewGuid().ToString("N");

        context.Items[CorrelationIdItemKey] = correlationId;
        context.Response.Headers[CorrelationIdHeader] = correlationId;

        Stopwatch stopwatch = Stopwatch.StartNew();
        try
        {
            await _next(context);
        }
        finally
        {
            stopwatch.Stop();
            int statusCode = context.Response.StatusCode;
            long elapsedMs = stopwatch.ElapsedMilliseconds;

            _metrics.RecordRequest(statusCode, elapsedMs);

            string actor = context.User.Identity?.IsAuthenticated == true
                ? context.User.FindFirst("person_id")?.Value ?? "authenticated"
                : "anonymous";
            string clientIp = context.Connection.RemoteIpAddress?.ToString() ?? "unknown";

            if (statusCode >= 500)
            {
                _logger.LogError(
                    "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms (Actor={Actor}, IP={ClientIp}, CorrelationId={CorrelationId})",
                    context.Request.Method, context.Request.Path, statusCode, elapsedMs, actor, clientIp, correlationId);
            }
            else if (statusCode == StatusCodes.Status401Unauthorized
                     || statusCode == StatusCodes.Status403Forbidden
                     || statusCode == StatusCodes.Status429TooManyRequests)
            {
                _logger.LogWarning(
                    "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms (Actor={Actor}, IP={ClientIp}, CorrelationId={CorrelationId})",
                    context.Request.Method, context.Request.Path, statusCode, elapsedMs, actor, clientIp, correlationId);
            }
            else
            {
                _logger.LogInformation(
                    "HTTP {Method} {Path} responded {StatusCode} in {ElapsedMs}ms (Actor={Actor}, IP={ClientIp}, CorrelationId={CorrelationId})",
                    context.Request.Method, context.Request.Path, statusCode, elapsedMs, actor, clientIp, correlationId);
            }
        }
    }
}
