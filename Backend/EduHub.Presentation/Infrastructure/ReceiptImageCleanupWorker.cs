using EduHub.Business;
using EduHub.Data;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Periodically removes receipt image bytes whose 7-day retention period after
/// acceptance or rejection has passed, while keeping all payment and review metadata.
/// </summary>
public class ReceiptImageCleanupWorker : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly IConfiguration _configuration;
    private readonly ILogger<ReceiptImageCleanupWorker> _logger;

    public ReceiptImageCleanupWorker(
        IServiceScopeFactory scopeFactory,
        IConfiguration configuration,
        ILogger<ReceiptImageCleanupWorker> logger)
    {
        _scopeFactory = scopeFactory;
        _configuration = configuration;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        int intervalMinutes = _configuration.GetValue<int?>("ReceiptCleanup:IntervalMinutes") ?? 60;
        if (intervalMinutes < 1)
        {
            intervalMinutes = 60;
        }

        TimeSpan interval = TimeSpan.FromMinutes(intervalMinutes);

        // Wait one interval before the first pass so startup does not fail if DB is not yet configured.
        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(interval, stoppingToken);
                await RunOnceAsync(stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                break;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Receipt image cleanup pass failed.");
            }
        }
    }

    private async Task RunOnceAsync(CancellationToken cancellationToken)
    {
        using IServiceScope scope = _scopeFactory.CreateScope();
        DatabaseConnectionFactory connectionFactory =
            scope.ServiceProvider.GetRequiredService<DatabaseConnectionFactory>();
        ReceiptImageCleanupService cleanupService =
            scope.ServiceProvider.GetRequiredService<ReceiptImageCleanupService>();

        int cleaned = await cleanupService.CleanupDueImagesAsync(
            connectionFactory,
            DateTime.UtcNow,
            cancellationToken);

        if (cleaned > 0)
        {
            _logger.LogInformation("Receipt image cleanup removed bytes for {Count} expired receipt(s).", cleaned);
        }
    }
}
