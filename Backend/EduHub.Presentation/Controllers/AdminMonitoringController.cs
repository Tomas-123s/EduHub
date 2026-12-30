using EduHub.Data;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/admin/monitoring")]
[Authorize]
public class AdminMonitoringController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly ApiAccessHelper _accessHelper;
    private readonly AppMonitoringMetrics _metrics;
    private readonly AdaptiveLoadMonitor _loadMonitor;
    private readonly AuditLogger _auditLogger;

    public AdminMonitoringController(
        DatabaseConnectionFactory connectionFactory,
        ApiAccessHelper accessHelper,
        AppMonitoringMetrics metrics,
        AdaptiveLoadMonitor loadMonitor,
        AuditLogger auditLogger)
    {
        _connectionFactory = connectionFactory;
        _accessHelper = accessHelper;
        _metrics = metrics;
        _loadMonitor = loadMonitor;
        _auditLogger = auditLogger;
    }

    [HttpGet("metrics")]
    public async Task<ActionResult<MonitoringSnapshot>> GetMetrics(CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(_metrics.GetSnapshot(_loadMonitor.InFlightRequests));
    }

    [HttpGet("audit-logs")]
    public async Task<ActionResult<List<AuditEntry>>> GetRecentAuditLogs(
        [FromQuery] int count = 30,
        CancellationToken cancellationToken = default)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(_auditLogger.GetRecentEntries(count));
    }
}
