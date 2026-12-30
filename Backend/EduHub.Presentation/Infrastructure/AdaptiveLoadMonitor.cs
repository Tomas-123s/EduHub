namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Tracks active in-flight HTTP requests to apply simple adaptive rate limiting under load.
/// </summary>
public class AdaptiveLoadMonitor
{
    private int _inFlightRequests;

    public int InFlightRequests => Volatile.Read(ref _inFlightRequests);

    public void Enter() => Interlocked.Increment(ref _inFlightRequests);

    public void Exit() => Interlocked.Decrement(ref _inFlightRequests);

    /// <summary>
    /// Scales a base permit limit down when the server is under heavier concurrent load.
    /// </summary>
    public int GetAdaptiveLimit(int baseLimit)
    {
        int current = InFlightRequests;
        double factor = current switch
        {
            >= 100 => 0.30, // High load: keep 30% capacity per caller
            >= 50 => 0.60,  // Elevated load: keep 60% capacity per caller
            _ => 1.0        // Normal load: full limit
        };

        return Math.Max(1, (int)Math.Floor(baseLimit * factor));
    }
}
