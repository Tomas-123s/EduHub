using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/admin/teacher-spaces/{teacherSpaceId:long}/payment-account")]
[Authorize]
public class AdminTeacherPaymentAccountsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly ApiAccessHelper _accessHelper;
    private readonly TeacherPaymentAccountService _accountService;

    public AdminTeacherPaymentAccountsController(
        DatabaseConnectionFactory connectionFactory,
        ApiAccessHelper accessHelper,
        TeacherPaymentAccountService accountService)
    {
        _connectionFactory = connectionFactory;
        _accessHelper = accessHelper;
        _accountService = accountService;
    }

    [HttpGet]
    public async Task<ActionResult<TeacherPaymentAccount>> Get(long teacherSpaceId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        TeacherPaymentAccount? account = await _accountService.GetAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        return account is null ? NotFound() : Ok(account);
    }

    [HttpPut]
    public async Task<IActionResult> Save(
        long teacherSpaceId,
        [FromBody] ConfigureTeacherPaymentAccountRequest request,
        CancellationToken cancellationToken)
    {
        await _accountService.SaveAsync(
            _connectionFactory, teacherSpaceId, request.MerchantAccountId, request.IsActive,
            User.GetPersonId(), cancellationToken);
        return NoContent();
    }
}
