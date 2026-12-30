using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/teacher-profile/me/teaching-profile")]
[Authorize]
public class TeacherTeachingProfileController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly TeacherTeachingProfileService _service;

    public TeacherTeachingProfileController(DatabaseConnectionFactory connectionFactory, TeacherTeachingProfileService service)
    {
        _connectionFactory = connectionFactory;
        _service = service;
    }

    [HttpGet("/api/teaching-subjects")]
    [AllowAnonymous]
    public async Task<ActionResult<List<string>>> GetSubjects([FromQuery] List<string> stages, CancellationToken cancellationToken)
    {
        return Ok(await _service.GetAvailableSubjectsAsync(_connectionFactory, stages, cancellationToken));
    }

    [HttpGet]
    public async Task<ActionResult<TeacherTeachingProfile>> Get(CancellationToken cancellationToken)
    {
        UserAccount? account = await UserAccount.GetByPersonIdAsync(_connectionFactory, User.GetPersonId(), cancellationToken: cancellationToken);
        if (account?.AccountType != "Teacher") return Forbid();
        TeacherTeachingProfile? profile = await _service.GetAsync(_connectionFactory, account.PersonId, cancellationToken);
        return profile is null ? NotFound() : Ok(profile);
    }

    [HttpPut]
    public async Task<IActionResult> Save([FromBody] SaveTeacherTeachingProfileRequest request, CancellationToken cancellationToken)
    {
        UserAccount? account = await UserAccount.GetByPersonIdAsync(_connectionFactory, User.GetPersonId(), cancellationToken: cancellationToken);
        if (account?.AccountType != "Teacher") return Forbid();
        TeacherTeachingProfile? existing = await _service.GetAsync(_connectionFactory, account.PersonId, cancellationToken);
        if (existing?.IsConfigured == true)
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { error = "لا يمكن تعديل المادة والمراحل الدراسية بعد إنشاء الحساب." });
        }
        await _service.SaveAsync(_connectionFactory, account.PersonId, request.SubjectName, request.Stages, cancellationToken);
        return NoContent();
    }
}
