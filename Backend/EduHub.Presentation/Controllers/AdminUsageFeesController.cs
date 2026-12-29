using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/admin/usage-fees")]
[Authorize]
public class AdminUsageFeesController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly PlatformFeeService _platformFeeService;
    private readonly ApiAccessHelper _accessHelper;

    public AdminUsageFeesController(
        DatabaseConnectionFactory connectionFactory,
        PlatformFeeService platformFeeService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _platformFeeService = platformFeeService;
        _accessHelper = accessHelper;
    }

    [HttpGet]
    public async Task<ActionResult<PlatformFeeSettings>> GetSettings(CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        PlatformFeeSettings? settings = await _platformFeeService.GetSettingsAsync(_connectionFactory, cancellationToken);
        return settings is null ? NotFound(new { error = "Platform fee settings are not initialized." }) : Ok(settings);
    }

    [HttpPut]
    public async Task<IActionResult> UpdateSettings(
        [FromBody] ConfigurePlatformFeesRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        bool updated = await _platformFeeService.UpdateSettingsAsync(
            _connectionFactory,
            request.OfflineCouponUnitPrice,
            request.OnlineFeeType,
            request.OnlineFeeValue,
            request.VideoUploadFee,
            actorPersonId,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Platform fee settings are not initialized." });
    }
}
