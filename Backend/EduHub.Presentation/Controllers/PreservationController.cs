using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/preservation")]
[Authorize]
public class PreservationController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly PreservationService _preservationService;
    private readonly ApiAccessHelper _accessHelper;

    public PreservationController(
        DatabaseConnectionFactory connectionFactory,
        PreservationService preservationService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _preservationService = preservationService;
        _accessHelper = accessHelper;
    }

    [HttpGet("/api/teacher-spaces/{teacherSpaceId:long}/preservation")]
    public async Task<ActionResult<List<SpacePreservationRecord>>> GetBySpace(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        return Ok(await _preservationService.GetBySpaceAsync(_connectionFactory, teacherSpaceId, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> CreateRecord(
        [FromBody] CreatePreservationRecordRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long id = await _preservationService.CreateRecordAsync(
            _connectionFactory,
            request.TeacherSpaceId,
            request.AcademicYearId,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { spacePreservationRecordId = id });
    }

    [HttpPost("{spacePreservationRecordId:long}/receipts")]
    [RequestSizeLimit(ReceiptImageProcessor.MaxInputBytes + 1024 * 1024)]
    public async Task<IActionResult> SubmitReceipt(
        long spacePreservationRecordId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        byte[] bytes = await FormFileHelper.ReadBytesAsync(file, ReceiptImageProcessor.MaxInputBytes, cancellationToken);
        long receiptId = await _preservationService.SubmitReceiptAsync(
            _connectionFactory,
            spacePreservationRecordId,
            bytes,
            file.ContentType,
            file.FileName,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { preservationReceiptSubmissionId = receiptId });
    }

    [HttpPost("receipts/{receiptId:long}/review")]
    public async Task<IActionResult> ReviewReceipt(
        long receiptId,
        [FromBody] ReviewReceiptRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        bool reviewed = await _preservationService.ReviewReceiptAsync(
            _connectionFactory,
            receiptId,
            actorPersonId,
            request.Accept,
            request.ReviewNotes,
            cancellationToken);

        return reviewed ? NoContent() : NotFound(new { error = "Receipt not found." });
    }

    [HttpGet("{spacePreservationRecordId:long}/receipts")]
    public async Task<ActionResult<List<ReceiptMetadataResponse>>> GetReceipts(
        long spacePreservationRecordId,
        CancellationToken cancellationToken)
    {
        List<PreservationReceiptSubmission> receipts = await _preservationService.GetReceiptsAsync(
            _connectionFactory,
            spacePreservationRecordId,
            cancellationToken);

        return Ok(receipts.Select(r => new ReceiptMetadataResponse(
            r.PreservationReceiptSubmissionId,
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

    [HttpPost("{spacePreservationRecordId:long}/refresh-overdue")]
    public async Task<IActionResult> RefreshOverdue(
        long spacePreservationRecordId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        bool updated = await _preservationService.RefreshOverdueStatusAsync(
            _connectionFactory,
            spacePreservationRecordId,
            DateTime.UtcNow,
            cancellationToken);

        return Ok(new { updated });
    }

    [HttpPost("{spacePreservationRecordId:long}/check-deletion-eligibility")]
    public async Task<IActionResult> CheckDeletionEligibility(
        long spacePreservationRecordId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        bool updated = await _preservationService.MarkEligibleForDeletionIfNeededAsync(
            _connectionFactory,
            spacePreservationRecordId,
            DateTime.UtcNow,
            cancellationToken);

        return Ok(new { eligibleUpdated = updated });
    }
}
