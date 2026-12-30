using System.Collections.Concurrent;
using System.Text.Json;

namespace EduHub.Presentation.Infrastructure;

public record AuditEntry(
    DateTime TimestampUtc,
    string EventType,
    string Outcome,
    string? ActorPersonId,
    string? Target,
    string? ClientIp,
    string? CorrelationId,
    string? Details);

/// <summary>
/// Records structured security and admin audit events without logging secrets (passwords, JWTs, or OTP codes).
/// Writes to ILogger, a small in-memory ring buffer for admin monitoring, and daily JSONL files under Logs/.
/// </summary>
public class AuditLogger
{
    private const int MaxRecentEntries = 100;
    private readonly ILogger<AuditLogger> _logger;
    private readonly string _logDirectory;
    private readonly ConcurrentQueue<AuditEntry> _recentEntries = new();
    private readonly SemaphoreSlim _fileLock = new(1, 1);

    public AuditLogger(ILogger<AuditLogger> logger, IWebHostEnvironment environment)
    {
        ArgumentNullException.ThrowIfNull(logger);
        ArgumentNullException.ThrowIfNull(environment);
        _logger = logger;
        _logDirectory = Path.Combine(environment.ContentRootPath, "Logs");
    }

    public async Task LogAsync(
        HttpContext? httpContext,
        string eventType,
        string outcome,
        string? actorPersonId = null,
        string? target = null,
        string? details = null)
    {
        string? resolvedActor = actorPersonId
            ?? (httpContext?.User.Identity?.IsAuthenticated == true
                ? httpContext.User.FindFirst("person_id")?.Value
                : null);

        string? clientIp = httpContext?.Connection.RemoteIpAddress?.ToString();
        string? correlationId = httpContext?.Items.TryGetValue(RequestLoggingMiddleware.CorrelationIdItemKey, out object? value) == true
            ? value?.ToString()
            : httpContext?.TraceIdentifier;

        AuditEntry entry = new(
            TimestampUtc: DateTime.UtcNow,
            EventType: eventType,
            Outcome: outcome,
            ActorPersonId: resolvedActor,
            Target: target,
            ClientIp: clientIp,
            CorrelationId: correlationId,
            Details: details);

        _recentEntries.Enqueue(entry);
        while (_recentEntries.Count > MaxRecentEntries && _recentEntries.TryDequeue(out _))
        {
        }

        _logger.LogInformation(
            "[AUDIT] Event={EventType} Outcome={Outcome} Actor={Actor} Target={Target} IP={ClientIp} CorrelationId={CorrelationId} Details={Details}",
            entry.EventType,
            entry.Outcome,
            entry.ActorPersonId ?? "anonymous",
            entry.Target ?? "-",
            entry.ClientIp ?? "unknown",
            entry.CorrelationId ?? "-",
            entry.Details ?? "-");

        try
        {
            await WriteToDailyFileAsync(entry);
        }
        catch (Exception ex)
        {
            // Never break the user request if disk logging fails.
            _logger.LogWarning(ex, "[AUDIT] Failed to write audit entry to daily log file.");
        }
    }

    public List<AuditEntry> GetRecentEntries(int count = 30)
    {
        int take = Math.Clamp(count, 1, MaxRecentEntries);
        return _recentEntries.Reverse().Take(take).ToList();
    }

    private async Task WriteToDailyFileAsync(AuditEntry entry)
    {
        string filePath = Path.Combine(_logDirectory, $"audit-{entry.TimestampUtc:yyyy-MM-dd}.jsonl");
        string line = JsonSerializer.Serialize(entry) + Environment.NewLine;

        await _fileLock.WaitAsync();
        try
        {
            Directory.CreateDirectory(_logDirectory);
            await File.AppendAllTextAsync(filePath, line);
        }
        finally
        {
            _fileLock.Release();
        }
    }
}
