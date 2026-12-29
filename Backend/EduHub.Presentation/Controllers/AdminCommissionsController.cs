using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/admin/commissions")]
[Authorize]
[NonController]
public class AdminCommissionsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly CommissionSettingService _settingService;
    private readonly CommissionBillingService _billingService;
    private readonly CommissionSettlementService _settlementService;
    private readonly ApiAccessHelper _accessHelper;

    public AdminCommissionsController(
        DatabaseConnectionFactory connectionFactory,
        CommissionSettingService settingService,
        CommissionBillingService billingService,
        CommissionSettlementService settlementService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _settingService = settingService;
        _billingService = billingService;
        _settlementService = settlementService;
        _accessHelper = accessHelper;
    }

    [HttpGet("courses/{courseId:long}/setting")]
    public async Task<ActionResult<CourseCommissionSetting>> GetCurrentSetting(
        long courseId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        CourseCommissionSetting? setting = await _settingService.GetCurrentAsync(_connectionFactory, courseId, cancellationToken);
        return setting is null ? NotFound(new { error = "Commission setting not found." }) : Ok(setting);
    }

    [HttpPost("courses/{courseId:long}/setting")]
    public async Task<IActionResult> ConfigureSetting(
        long courseId,
        [FromBody] ConfigureCommissionRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        long id = await _settingService.ConfigureAsync(
            _connectionFactory,
            courseId,
            request.CommissionType,
            request.CommissionValue,
            actorPersonId,
            request.EffectiveFrom,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { courseCommissionSettingId = id });
    }

    [HttpPost("statements")]
    public async Task<IActionResult> GenerateStatement(
        [FromBody] GenerateMonthlyStatementRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long statementId = await _billingService.GenerateMonthlyStatementAsync(
            _connectionFactory,
            request.TeacherSpaceId,
            request.BillingYear,
            request.BillingMonth,
            DateTime.UtcNow,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { monthlyCommissionStatementId = statementId });
    }

    [HttpGet("statements/{statementId:long}")]
    public async Task<ActionResult<MonthlyCommissionStatement>> GetStatement(
        long statementId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        MonthlyCommissionStatement? statement = await _billingService.GetStatementAsync(_connectionFactory, statementId, cancellationToken);
        return statement is null ? NotFound(new { error = "Statement not found." }) : Ok(statement);
    }

    [HttpGet("statements/{statementId:long}/course-dues")]
    public async Task<ActionResult<List<MonthlyCourseDue>>> GetCourseDues(
        long statementId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _billingService.GetCourseDuesAsync(_connectionFactory, statementId, cancellationToken));
    }

    [HttpPost("statements/{statementId:long}/due-date")]
    public async Task<IActionResult> ChangeDueDate(
        long statementId,
        [FromBody] ChangeCommissionDueDateRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        long changeId = await _billingService.ChangeDueDateAsync(
            _connectionFactory,
            statementId,
            request.ChangeType,
            request.NewDueAt,
            request.Reason,
            actorPersonId,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { commissionDueDateChangeId = changeId });
    }

    [HttpPost("statements/{statementId:long}/waive")]
    public async Task<IActionResult> Waive(
        long statementId,
        [FromBody] WaiveCommissionRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        long changeId = await _billingService.WaiveAsync(
            _connectionFactory,
            statementId,
            request.Reason,
            actorPersonId,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { commissionDueDateChangeId = changeId });
    }

    [HttpPost("statements/{statementId:long}/check-overdue")]
    public async Task<IActionResult> CheckOverdue(long statementId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        bool marked = await _billingService.MarkOverdueIfNeededAsync(
            _connectionFactory,
            statementId,
            DateTime.UtcNow,
            cancellationToken);

        return Ok(new { markedOverdue = marked });
    }

    [HttpPost("statements/{statementId:long}/settlements")]
    public async Task<IActionResult> CreateSettlement(long statementId, CancellationToken cancellationToken)
    {
        long settlementId = await _settlementService.CreateSettlementAsync(
            _connectionFactory,
            statementId,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { monthlyCommissionSettlementId = settlementId });
    }

    [HttpPost("settlements/{settlementId:long}/receipts")]
    [RequestSizeLimit(ReceiptImageProcessor.MaxInputBytes + 1024 * 1024)]
    public async Task<IActionResult> SubmitSettlementReceipt(
        long settlementId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        byte[] bytes = await FormFileHelper.ReadBytesAsync(file, ReceiptImageProcessor.MaxInputBytes, cancellationToken);
        long receiptId = await _settlementService.SubmitReceiptAsync(
            _connectionFactory,
            settlementId,
            bytes,
            file.ContentType,
            file.FileName,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { monthlyCommissionSettlementReceiptId = receiptId });
    }

    [HttpPost("settlement-receipts/{receiptId:long}/review")]
    public async Task<IActionResult> ReviewSettlementReceipt(
        long receiptId,
        [FromBody] ReviewReceiptRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        bool reviewed = await _settlementService.ReviewReceiptAsync(
            _connectionFactory,
            receiptId,
            actorPersonId,
            request.Accept,
            request.ReviewNotes,
            cancellationToken);

        return reviewed ? NoContent() : NotFound(new { error = "Receipt not found." });
    }

    [HttpGet("settlements/{settlementId:long}/receipts")]
    public async Task<ActionResult<List<ReceiptMetadataResponse>>> GetSettlementReceipts(
        long settlementId,
        CancellationToken cancellationToken)
    {
        List<MonthlyCommissionSettlementReceipt> receipts = await _settlementService.GetReceiptsAsync(
            _connectionFactory,
            settlementId,
            cancellationToken);

        return Ok(receipts.Select(r => new ReceiptMetadataResponse(
            r.MonthlyCommissionSettlementReceiptId,
            r.ImageContentType,
            r.OriginalFileName,
            r.Status,
            r.SubmittedAt,
            r.ReviewedByPersonId,
            r.ReviewerNameSnapshot,
            r.ReviewedAt,
            r.ReviewNotes,
            r.ImageDeleteAfter,
            r.ImageDeletedAt,
            r.ImageData is not null && r.ImageData.Length > 0)).ToList());
    }
}
