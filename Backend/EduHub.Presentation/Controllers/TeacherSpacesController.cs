using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/teacher-spaces")]
[Authorize]
public class TeacherSpacesController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly TeacherSpaceService _teacherSpaceService;
    private readonly SpaceBlockingService _blockingService;
    private readonly StudentPromotionService _promotionService;
    private readonly ApiAccessHelper _accessHelper;
    private readonly AppCacheHelper _cache;

    public TeacherSpacesController(
        DatabaseConnectionFactory connectionFactory,
        TeacherSpaceService teacherSpaceService,
        SpaceBlockingService blockingService,
        StudentPromotionService promotionService,
        ApiAccessHelper accessHelper,
        AppCacheHelper cache)
    {
        _connectionFactory = connectionFactory;
        _teacherSpaceService = teacherSpaceService;
        _blockingService = blockingService;
        _promotionService = promotionService;
        _accessHelper = accessHelper;
        _cache = cache;
    }

    [HttpGet]
    public async Task<ActionResult<PagedResult<TeacherSpace>>> GetPage(
        [FromQuery] int pageNumber = 1,
        [FromQuery] int pageSize = 20,
        [FromQuery] string? search = null,
        CancellationToken cancellationToken = default)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _teacherSpaceService.GetPageAsync(_connectionFactory, pageNumber, pageSize, search, cancellationToken));
    }

    [HttpGet("subjects")]
    public async Task<ActionResult<List<string>>> GetSubjects(CancellationToken cancellationToken = default)
    {
        List<string> subjects = await _cache.GetOrCreateAsync(
            _cache.SubjectsKey,
            TimeSpan.FromMinutes(30),
            () => TeachingSubject.GetAllActiveAsync(_connectionFactory, cancellationToken));

        return Ok(subjects);
    }

    [HttpGet("browse")]
    public async Task<ActionResult<List<TeacherSpaceSummary>>> Browse(
        [FromQuery] string? search = null,
        [FromQuery] string? subject = null,
        CancellationToken cancellationToken = default)
    {
        List<TeacherSpaceSummary> items = await _cache.GetOrCreateAsync(
            _cache.SpacesBrowseKey(search, subject),
            TimeSpan.FromMinutes(2),
            () => _teacherSpaceService.BrowseActiveAsync(_connectionFactory, search, subject, cancellationToken));

        return Ok(items);
    }

    [HttpGet("my-joined")]
    public async Task<ActionResult<List<TeacherSpaceSummary>>> GetMyJoined(CancellationToken cancellationToken = default)
    {
        List<TeacherSpaceSummary> items = await _teacherSpaceService.GetJoinedByStudentAsync(
            _connectionFactory,
            User.GetPersonId(),
            cancellationToken);

        return Ok(items);
    }

    [HttpGet("{teacherSpaceId:long}/image")]
    [AllowAnonymous]
    public async Task<IActionResult> GetTeacherImage(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        var image = await _cache.GetOrCreateAsync(
            _cache.SpaceImageKey(teacherSpaceId),
            TimeSpan.FromMinutes(30),
            async () => await _teacherSpaceService.GetTeacherImageAsync(_connectionFactory, teacherSpaceId, cancellationToken));

        if (image is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=1800";
        return File(image.Value.Data, image.Value.ContentType);
    }

    [HttpPut("{teacherSpaceId:long}/image")]
    [RequestSizeLimit(ReceiptImageProcessor.MaxInputBytes + 1024 * 1024)]
    public async Task<IActionResult> UploadTeacherImage(
        long teacherSpaceId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);

        byte[] bytes = await FormFileHelper.ReadBytesAsync(file, ReceiptImageProcessor.MaxInputBytes, cancellationToken);
        bool updated = await _teacherSpaceService.UpdateTeacherImageAsync(
            _connectionFactory,
            teacherSpaceId,
            bytes,
            file.ContentType,
            file.FileName,
            cancellationToken);

        if (updated)
        {
            _cache.InvalidateSpaceImage(teacherSpaceId);
        }

        return updated ? NoContent() : NotFound(new { error = "TeacherSpace not found." });
    }

    [HttpGet("mine")]
    public async Task<ActionResult<TeacherSpace>> GetMine(CancellationToken cancellationToken)
    {
        TeacherSpace? space = await _teacherSpaceService.GetByOwnerAsync(
            _connectionFactory,
            User.GetPersonId(),
            cancellationToken);

        return space is null ? NotFound(new { error = "TeacherSpace not found for this user." }) : Ok(space);
    }

    [HttpGet("{teacherSpaceId:long}")]
    public async Task<ActionResult<TeacherSpace>> GetById(long teacherSpaceId, CancellationToken cancellationToken)
    {
        TeacherSpace? space = await _teacherSpaceService.GetByIdAsync(_connectionFactory, teacherSpaceId, cancellationToken);
        return space is null ? NotFound(new { error = "TeacherSpace not found." }) : Ok(space);
    }

    [HttpGet("{teacherSpaceId:long}/admin-overview")]
    public async Task<ActionResult<TeacherSpaceAdminOverview>> GetAdminOverview(long teacherSpaceId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        TeacherSpaceAdminOverview? overview = await _teacherSpaceService.GetAdminOverviewAsync(_connectionFactory, teacherSpaceId, cancellationToken);
        return overview is null ? NotFound(new { error = "TeacherSpace not found." }) : Ok(overview);
    }

    [HttpPost]
    public async Task<IActionResult> Create(
        [FromBody] CreateTeacherSpaceRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        if (request.OwnerPersonId != actorPersonId)
        {
            await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);
        }

        long id = await _teacherSpaceService.CreateAsync(
            _connectionFactory,
            request.OwnerPersonId,
            request.Name,
            cancellationToken);

        _cache.InvalidateSpaces();
        return CreatedAtAction(nameof(GetById), new { teacherSpaceId = id }, new { teacherSpaceId = id });
    }

    [HttpPut("{teacherSpaceId:long}/name")]
    public async Task<IActionResult> UpdateName(
        long teacherSpaceId,
        [FromBody] UpdateTeacherSpaceNameRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);

        bool updated = await _teacherSpaceService.UpdateNameAsync(
            _connectionFactory,
            teacherSpaceId,
            request.Name,
            cancellationToken);

        if (updated) _cache.InvalidateSpaces();
        return updated ? NoContent() : NotFound(new { error = "TeacherSpace not found." });
    }

    [HttpPut("{teacherSpaceId:long}/description")]
    public async Task<IActionResult> UpdateDescription(long teacherSpaceId, [FromBody] UpdateTeacherSpaceDescriptionRequest request, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        bool updated = await _teacherSpaceService.UpdateDescriptionAsync(_connectionFactory, teacherSpaceId, request.Description, cancellationToken);
        if (updated) _cache.InvalidateSpaces();
        return updated ? NoContent() : NotFound(new { error = "TeacherSpace not found." });
    }

    [HttpGet("{teacherSpaceId:long}/rating")]
    public async Task<ActionResult<byte?>> GetMyRating(long teacherSpaceId, CancellationToken cancellationToken)
    {
        return Ok(await _teacherSpaceService.GetStudentRatingAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken));
    }

    [HttpPost("{teacherSpaceId:long}/rating")]
    public async Task<IActionResult> Rate(long teacherSpaceId, [FromBody] RateTeacherSpaceRequest request, CancellationToken cancellationToken)
    {
        await _teacherSpaceService.RateAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), request.Rating, cancellationToken);
        _cache.InvalidateSpaces();
        return NoContent();
    }

    [HttpGet("{teacherSpaceId:long}/blocking-reasons")]
    public async Task<ActionResult<List<SpaceBlockingReason>>> GetActiveBlockingReasons(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        return Ok(await _blockingService.GetActiveReasonsAsync(_connectionFactory, teacherSpaceId, cancellationToken));
    }

    [HttpPost("{teacherSpaceId:long}/blocking-reasons")]
    public async Task<IActionResult> AddBlockingReason(
        long teacherSpaceId,
        [FromBody] AddBlockingReasonRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        long reasonId = await _blockingService.AddBlockingReasonAsync(
            _connectionFactory,
            teacherSpaceId,
            request.ReasonType,
            request.MonthlyCommissionStatementId,
            request.TeacherSubscriptionId,
            request.SpacePreservationRecordId,
            actorPersonId,
            request.Details,
            cancellationToken);

        _cache.InvalidateSpaces();
        return StatusCode(StatusCodes.Status201Created, new { spaceBlockingReasonId = reasonId });
    }

    [HttpPost("blocking-reasons/{spaceBlockingReasonId:long}/resolve")]
    public async Task<IActionResult> ResolveBlockingReason(
        long spaceBlockingReasonId,
        [FromBody] ResolveBlockingReasonRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        bool resolved = await _blockingService.ResolveBlockingReasonAsync(
            _connectionFactory,
            spaceBlockingReasonId,
            actorPersonId,
            request.NewStatus,
            request.ResolutionNote,
            cancellationToken);

        if (resolved) _cache.InvalidateSpaces();
        return resolved ? NoContent() : NotFound(new { error = "Blocking reason not found." });
    }

    [HttpGet("{teacherSpaceId:long}/status-history")]
    public async Task<ActionResult<List<TeacherSpaceStatusHistory>>> GetStatusHistory(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        return Ok(await _blockingService.GetStatusHistoryAsync(_connectionFactory, teacherSpaceId, cancellationToken));
    }

    [HttpGet("/api/students/{studentPersonId:long}/study-year-history")]
    public async Task<ActionResult<List<StudentStudyYearHistory>>> GetPromotionHistory(
        long studentPersonId,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        if (actorPersonId != studentPersonId)
        {
            await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);
        }

        return Ok(await _promotionService.GetHistoryAsync(_connectionFactory, studentPersonId, cancellationToken));
    }
}
