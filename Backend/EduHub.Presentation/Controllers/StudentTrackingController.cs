using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Authorize]
public sealed class StudentTrackingController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly StudentTrackingService _trackingService;
    private readonly ApiAccessHelper _accessHelper;

    public StudentTrackingController(DatabaseConnectionFactory connectionFactory, StudentTrackingService trackingService, ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _trackingService = trackingService;
        _accessHelper = accessHelper;
    }

    [HttpGet("api/teacher-spaces/{teacherSpaceId:long}/students")]
    public async Task<ActionResult<List<TrackedStudent>>> GetTeacherStudents(
        long teacherSpaceId, [FromQuery] string mode = "All", CancellationToken cancellationToken = default)
    {
        ValidateMode(mode);
        await _accessHelper.EnsureSpacePermissionAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);
        return Ok(await _trackingService.GetTeacherStudentsAsync(_connectionFactory, teacherSpaceId, mode, cancellationToken));
    }

    [HttpGet("api/teacher-spaces/{teacherSpaceId:long}/students/{personId:long}")]
    public async Task<ActionResult<StudentTrackingDetails>> GetTeacherStudentDetails(
        long teacherSpaceId, long personId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);
        StudentTrackingDetails? details = await _trackingService.GetStudentDetailsAsync(_connectionFactory, personId, teacherSpaceId, cancellationToken);
        if (details is null || details.Teachers.Count == 0 || details.Teachers[0].TeacherSpaceId != teacherSpaceId)
            return NotFound(new { error = "Student was not found in this TeacherSpace." });
        return Ok(details);
    }

    [HttpGet("api/admin/students")]
    public async Task<ActionResult<List<TrackedStudent>>> GetAllStudents(
        [FromQuery] string mode = "All", CancellationToken cancellationToken = default)
    {
        ValidateMode(mode);
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _trackingService.GetAllStudentsAsync(_connectionFactory, mode, cancellationToken));
    }

    [HttpGet("api/admin/students/{personId:long}")]
    public async Task<ActionResult<StudentTrackingDetails>> GetStudentDetails(long personId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        StudentTrackingDetails? details = await _trackingService.GetStudentDetailsAsync(_connectionFactory, personId, null, cancellationToken);
        return details is null ? NotFound(new { error = "Student was not found." }) : Ok(details);
    }

    private static void ValidateMode(string mode)
    {
        if (mode is not ("All" or "Online" or "Offline"))
            throw new ArgumentException("Mode must be All, Online, or Offline.");
    }
}
