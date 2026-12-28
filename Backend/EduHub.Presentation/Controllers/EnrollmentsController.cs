using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/enrollments")]
[Authorize]
public class EnrollmentsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly EnrollmentService _enrollmentService;
    private readonly ApiAccessHelper _accessHelper;

    public EnrollmentsController(
        DatabaseConnectionFactory connectionFactory,
        EnrollmentService enrollmentService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _enrollmentService = enrollmentService;
        _accessHelper = accessHelper;
    }

    [HttpPost]
    public async Task<IActionResult> Enroll(
        [FromBody] CreateEnrollmentRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceMemberSelfOrPermissionAsync(
            _connectionFactory,
            request.SpaceMemberId,
            User.GetPersonId(),
            SpacePermissions.EnrollmentsManage,
            cancellationToken);

        long enrollmentId = await _enrollmentService.EnrollAsync(
            _connectionFactory,
            request.CourseId,
            request.SpaceMemberId,
            request.Mode,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { courseEnrollmentId = enrollmentId });
    }

    [HttpGet("active")]
    public async Task<ActionResult<CourseEnrollment>> GetActive(
        [FromQuery] long courseId,
        [FromQuery] long spaceMemberId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceMemberSelfOrPermissionAsync(
            _connectionFactory,
            spaceMemberId,
            User.GetPersonId(),
            SpacePermissions.EnrollmentsManage,
            cancellationToken);

        CourseEnrollment? enrollment = await _enrollmentService.GetActiveEnrollmentAsync(
            _connectionFactory,
            courseId,
            spaceMemberId,
            cancellationToken);

        return enrollment is null ? NotFound(new { error = "Active enrollment not found." }) : Ok(enrollment);
    }

    [HttpGet("member/{spaceMemberId:long}")]
    public async Task<ActionResult<PagedResult<CourseEnrollment>>> GetPageByMember(
        long spaceMemberId,
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        CancellationToken cancellationToken = default)
    {
        await _accessHelper.EnsureSpaceMemberSelfOrPermissionAsync(
            _connectionFactory,
            spaceMemberId,
            User.GetPersonId(),
            SpacePermissions.EnrollmentsManage,
            cancellationToken);

        return Ok(await _enrollmentService.GetPageBySpaceMemberIdAsync(
            _connectionFactory,
            spaceMemberId,
            pageNumber,
            pageSize,
            cancellationToken));
    }

    [HttpPost("{courseEnrollmentId:long}/cancel")]
    public async Task<IActionResult> Cancel(long courseEnrollmentId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureEnrollmentSelfOrPermissionAsync(
            _connectionFactory,
            courseEnrollmentId,
            User.GetPersonId(),
            SpacePermissions.EnrollmentsManage,
            cancellationToken);

        bool updated = await _enrollmentService.CancelAsync(_connectionFactory, courseEnrollmentId, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Enrollment not found." });
    }

    [HttpPost("{courseEnrollmentId:long}/complete")]
    public async Task<IActionResult> Complete(long courseEnrollmentId, CancellationToken cancellationToken)
    {
        CourseEnrollment enrollment = await CourseEnrollment.GetByIdAsync(_connectionFactory, courseEnrollmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment not found.");

        await _accessHelper.EnsureCourseAccessAsync(
            _connectionFactory,
            enrollment.CourseId,
            User.GetPersonId(),
            SpacePermissions.EnrollmentsManage,
            cancellationToken);

        bool updated = await _enrollmentService.CompleteAsync(_connectionFactory, courseEnrollmentId, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Enrollment not found." });
    }
}
