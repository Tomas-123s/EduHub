using System.Diagnostics;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Thread-safe in-memory monitoring counters for requests, errors, latency, and rate limiting.
/// </summary>
public class AppMonitoringMetrics
{
    private long _totalRequests;
    private long _clientErrors4xx;
    private long _rateLimited429;
    private long _serverErrors5xx;
    private long _authFailures;
    private long _totalLatencyMs;
    private readonly DateTime _startedAtUtc = DateTime.UtcNow;

    public void RecordRequest(int statusCode, long elapsedMs)
    {
        Interlocked.Increment(ref _totalRequests);
        Interlocked.Add(ref _totalLatencyMs, Math.Max(0, elapsedMs));

        if (statusCode == StatusCodes.Status429TooManyRequests)
        {
            Interlocked.Increment(ref _rateLimited429);
        }
        else if (statusCode == StatusCodes.Status401Unauthorized || statusCode == StatusCodes.Status403Forbidden)
        {
            Interlocked.Increment(ref _authFailures);
        }

        if (statusCode >= 500)
        {
            Interlocked.Increment(ref _serverErrors5xx);
        }
        else if (statusCode >= 400)
        {
            Interlocked.Increment(ref _clientErrors4xx);
        }
    }

    public MonitoringSnapshot GetSnapshot(int inFlightRequests)
    {
        long total = Interlocked.Read(ref _totalRequests);
        long totalLatency = Interlocked.Read(ref _totalLatencyMs);
        double avgLatencyMs = total == 0 ? 0 : Math.Round((double)totalLatency / total, 2);

        using Process currentProcess = Process.GetCurrentProcess();
        double memoryMb = Math.Round(currentProcess.WorkingSet64 / (1024.0 * 1024.0), 2);
        long uptimeSeconds = (long)(DateTime.UtcNow - _startedAtUtc).TotalSeconds;

        return new MonitoringSnapshot(
            StartedAtUtc: _startedAtUtc,
            UptimeSeconds: uptimeSeconds,
            InFlightRequests: inFlightRequests,
            TotalRequests: total,
            AverageLatencyMs: avgLatencyMs,
            ClientErrors4xx: Interlocked.Read(ref _clientErrors4xx),
            AuthFailures: Interlocked.Read(ref _authFailures),
            RateLimited429: Interlocked.Read(ref _rateLimited429),
            ServerErrors5xx: Interlocked.Read(ref _serverErrors5xx),
            ProcessMemoryMb: memoryMb);
    }
}

public record MonitoringSnapshot(
    DateTime StartedAtUtc,
    long UptimeSeconds,
    int InFlightRequests,
    long TotalRequests,
    double AverageLatencyMs,
    long ClientErrors4xx,
    long AuthFailures,
    long RateLimited429,
    long ServerErrors5xx,
    double ProcessMemoryMb);
