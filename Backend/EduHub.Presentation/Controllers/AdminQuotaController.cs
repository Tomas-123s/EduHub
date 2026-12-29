using EduHub.Business;
using EduHub.Data;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Authorize]
public class AdminQuotaController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly QuotaService _quotaService;
    private readonly ApiAccessHelper _accessHelper;

    public AdminQuotaController(
        DatabaseConnectionFactory connectionFactory,
        QuotaService quotaService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _quotaService = quotaService;
        _accessHelper = accessHelper;
    }

    [HttpGet("/api/teacher-spaces/{teacherSpaceId:long}/quota")]
    public async Task<IActionResult> GetQuotaUsage(long teacherSpaceId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(
            _connectionFactory,
            teacherSpaceId,
            User.GetPersonId(),
            cancellationToken);

        return Ok(new
        {
            students = await _quotaService.GetStudentUsageAsync(_connectionFactory, teacherSpaceId, cancellationToken),
            maxStudents = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "Students", cancellationToken),
            courses = await _quotaService.GetCourseUsageAsync(_connectionFactory, teacherSpaceId, cancellationToken),
            maxCourses = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "Courses", cancellationToken),
            videos = await _quotaService.GetVideoUsageAsync(_connectionFactory, teacherSpaceId, cancellationToken),
            maxVideos = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "Videos", cancellationToken),
            storageGB = await _quotaService.GetStorageUsageGBAsync(_connectionFactory, teacherSpaceId, cancellationToken),
            maxStorageGB = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "StorageGB", cancellationToken)
        });
    }

    [HttpPut("/api/admin/teacher-spaces/{teacherSpaceId:long}/quota-override")]
    public async Task<IActionResult> SetQuotaOverride(
        long teacherSpaceId,
        [FromBody] SetQuotaOverrideRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        bool saved = await _quotaService.SetOverrideAsync(
            _connectionFactory,
            teacherSpaceId,
            request.LimitType,
            request.OverrideMode,
            request.OverrideValue,
            actorPersonId,
            cancellationToken);

        return saved ? NoContent() : BadRequest(new { error = "Quota override could not be saved." });
    }
}
