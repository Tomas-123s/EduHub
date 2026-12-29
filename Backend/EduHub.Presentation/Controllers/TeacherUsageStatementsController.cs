using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Authorize]
public class TeacherUsageStatementsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly TeacherUsageStatementService _statementService;
    private readonly ApiAccessHelper _accessHelper;

    public TeacherUsageStatementsController(
        DatabaseConnectionFactory connectionFactory,
        TeacherUsageStatementService statementService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _statementService = statementService;
        _accessHelper = accessHelper;
    }

    [HttpGet("api/teacher-spaces/{teacherSpaceId:long}/usage-statements")]
    public async Task<ActionResult<List<TeacherUsageStatement>>> GetForSpace(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        return Ok(await _statementService.GetForSpaceAsync(_connectionFactory, teacherSpaceId, cancellationToken));
    }

    [HttpPost("api/admin/teacher-spaces/{teacherSpaceId:long}/usage-statements")]
    public async Task<IActionResult> Generate(
        long teacherSpaceId,
        [FromBody] GenerateUsageStatementRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        long id = await _statementService.GenerateAsync(
            _connectionFactory, teacherSpaceId, request.BillingYear, request.BillingMonth,
            User.GetPersonId(), cancellationToken);
        return Ok(new { teacherUsageStatementId = id });
    }
}
