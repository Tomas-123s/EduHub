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
    private readonly PaymobIntentionService _paymob;

    public TeacherUsageStatementsController(
        DatabaseConnectionFactory connectionFactory,
        TeacherUsageStatementService statementService,
        ApiAccessHelper accessHelper,
        PaymobIntentionService paymob)
    {
        _connectionFactory = connectionFactory;
        _statementService = statementService;
        _accessHelper = accessHelper;
        _paymob = paymob;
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

    [HttpPost("api/teacher-spaces/{teacherSpaceId:long}/usage-statements/{statementId:long}/checkout")]
    public async Task<IActionResult> CreateCheckout(
        long teacherSpaceId,
        long statementId,
        CancellationToken cancellationToken)
    {
        _paymob.EnsureConfigured();
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        TeacherUsageStatement preliminaryStatement = await TeacherUsageStatement.GetByIdAsync(
            _connectionFactory, statementId, cancellationToken)
            ?? throw new KeyNotFoundException("Usage statement was not found.");
        if (preliminaryStatement.TeacherSpaceIdSnapshot != teacherSpaceId)
            throw new UnauthorizedAccessException("Usage statement belongs to another TeacherSpace.");
        (long paymentId, decimal amount, TeacherUsageStatement statement) = await _statementService.BeginPaymentAsync(
            _connectionFactory, statementId, User.GetPersonId(), cancellationToken);
        Person teacher = await Person.GetByIdAsync(
            _connectionFactory, statement.TeacherPersonIdSnapshot, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Teacher account was not found.");
        PaymobCheckout checkout = await _paymob.CreateUsageStatementCheckoutAsync(
            statementId, amount, teacher.FullName, teacher.Phone, teacher.Email, cancellationToken);
        await PaymobPaymentOrderLink.SaveAsync(
            _connectionFactory, checkout.OrderId, "UsageStatement", statementId, cancellationToken);
        return Ok(new { teacherUsageStatementPaymentId = paymentId, checkoutUrl = checkout.CheckoutUrl });
    }
}
