using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/admin/subscriptions")]
[Authorize]
[NonController]
public class AdminSubscriptionsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly TeacherPlanService _planService;
    private readonly TeacherPlanDiscountService _planDiscountService;
    private readonly TeacherSubscriptionService _subscriptionService;
    private readonly TeacherSubscriptionPaymentService _paymentService;
    private readonly QuotaService _quotaService;
    private readonly ApiAccessHelper _accessHelper;
    private readonly AppCacheHelper _cache;

    public AdminSubscriptionsController(
        DatabaseConnectionFactory connectionFactory,
        TeacherPlanService planService,
        TeacherPlanDiscountService planDiscountService,
        TeacherSubscriptionService subscriptionService,
        TeacherSubscriptionPaymentService paymentService,
        QuotaService quotaService,
        ApiAccessHelper accessHelper,
        AppCacheHelper cache)
    {
        _connectionFactory = connectionFactory;
        _planService = planService;
        _planDiscountService = planDiscountService;
        _subscriptionService = subscriptionService;
        _paymentService = paymentService;
        _quotaService = quotaService;
        _accessHelper = accessHelper;
        _cache = cache;
    }

    [HttpGet("/api/plans")]
    public async Task<ActionResult<List<TeacherPlan>>> GetPlans(CancellationToken cancellationToken)
    {
        List<TeacherPlan> plans = await _cache.GetOrCreateAsync(
            _cache.PlansKey,
            TimeSpan.FromMinutes(10),
            () => _planService.GetAllAsync(_connectionFactory, cancellationToken));

        return Ok(plans);
    }

    [HttpPost("/api/admin/plans")]
    public async Task<IActionResult> CreatePlan(
        [FromBody] TeacherPlanRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long id = await _planService.CreateAsync(
            _connectionFactory,
            request.Name,
            request.Price,
            request.DurationDays,
            request.MaxStudents,
            request.MaxVideos,
            request.MaxStorageGB,
            request.MaxCourses,
            request.IsActive,
            request.DurationMonths,
            request.MaxOfflineStudents,
            request.MaxOnlineStudents,
            request.OnlineStudentFee,
            request.OnlineStudentFeeType,
            cancellationToken);

        _cache.InvalidatePlans();
        return StatusCode(StatusCodes.Status201Created, new { teacherPlanId = id });
    }

    [HttpPut("/api/admin/plans/{teacherPlanId:long}")]
    public async Task<IActionResult> UpdatePlan(
        long teacherPlanId,
        [FromBody] TeacherPlanRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        bool updated = await _planService.UpdateAsync(
            _connectionFactory,
            teacherPlanId,
            request.Name,
            request.Price,
            request.DurationDays,
            request.MaxStudents,
            request.MaxVideos,
            request.MaxStorageGB,
            request.MaxCourses,
            request.IsActive,
            request.DurationMonths,
            request.MaxOfflineStudents,
            request.MaxOnlineStudents,
            request.OnlineStudentFee,
            request.OnlineStudentFeeType,
            cancellationToken);

        if (updated) _cache.InvalidatePlans();
        return updated ? NoContent() : NotFound(new { error = "Plan not found." });
    }

    [HttpPut("/api/admin/plans/{teacherPlanId:long}/active")]
    public async Task<IActionResult> SetPlanActive(
        long teacherPlanId,
        [FromBody] SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        bool updated = await _planService.SetActiveAsync(
            _connectionFactory,
            teacherPlanId,
            request.IsActive,
            cancellationToken);

        if (updated) _cache.InvalidatePlans();
        return updated ? NoContent() : NotFound(new { error = "Plan not found." });
    }

    [HttpGet("/api/admin/plans/{teacherPlanId:long}/discounts")]
    public async Task<ActionResult<List<TeacherPlanDiscount>>> GetPlanDiscounts(
        long teacherPlanId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _planDiscountService.GetByPlanAsync(_connectionFactory, teacherPlanId, cancellationToken));
    }

    [HttpPost("/api/admin/plans/{teacherPlanId:long}/discounts")]
    public async Task<IActionResult> CreatePlanDiscount(
        long teacherPlanId,
        [FromBody] TeacherPlanDiscountRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long id = await _planDiscountService.CreateAsync(
            _connectionFactory,
            teacherPlanId,
            request.Name,
            request.DiscountType,
            request.DiscountValue,
            request.UsageMode,
            request.MaxUsesPerTeacher,
            request.StartsAt,
            request.ExpiresAt,
            request.IsActive,
            cancellationToken);

        _cache.InvalidatePlans();
        return StatusCode(StatusCodes.Status201Created, new { teacherPlanDiscountId = id });
    }

    [HttpPut("/api/admin/plan-discounts/{teacherPlanDiscountId:long}")]
    public async Task<IActionResult> UpdatePlanDiscount(
        long teacherPlanDiscountId,
        [FromBody] TeacherPlanDiscountRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        bool updated = await _planDiscountService.UpdateAsync(
            _connectionFactory,
            teacherPlanDiscountId,
            request.Name,
            request.DiscountType,
            request.DiscountValue,
            request.UsageMode,
            request.MaxUsesPerTeacher,
            request.StartsAt,
            request.ExpiresAt,
            request.IsActive,
            cancellationToken);

        _cache.InvalidatePlans();
        return updated ? NoContent() : NotFound(new { error = "Discount not found." });
    }

    [HttpPost]
    public async Task<IActionResult> CreateSubscription(
        [FromBody] CreateSubscriptionRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long id = await _subscriptionService.CreateAsync(
            _connectionFactory,
            request.TeacherSpaceId,
            request.TeacherPlanId,
            request.StartedAt,
            request.ActivateImmediately,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { teacherSubscriptionId = id });
    }

    [HttpPost("{teacherSubscriptionId:long}/activate")]
    public async Task<IActionResult> Activate(long teacherSubscriptionId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        bool updated = await _subscriptionService.ActivateAsync(_connectionFactory, teacherSubscriptionId, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Subscription not found." });
    }

    [HttpPost("{teacherSubscriptionId:long}/cancel")]
    public async Task<IActionResult> Cancel(long teacherSubscriptionId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        bool updated = await _subscriptionService.CancelAsync(_connectionFactory, teacherSubscriptionId, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Subscription not found." });
    }

    [HttpPost("{teacherSubscriptionId:long}/expire")]
    public async Task<IActionResult> Expire(long teacherSubscriptionId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        bool updated = await _subscriptionService.ExpireAsync(_connectionFactory, teacherSubscriptionId, DateTime.UtcNow, cancellationToken);
        return updated ? NoContent() : NotFound(new { error = "Subscription not found." });
    }

    [HttpGet("/api/teacher-spaces/{teacherSpaceId:long}/subscriptions")]
    public async Task<ActionResult<List<TeacherSubscription>>> GetBySpace(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);
        return Ok(await _subscriptionService.GetBySpaceAsync(_connectionFactory, teacherSpaceId, cancellationToken));
    }

    [HttpPost("{teacherSubscriptionId:long}/payments")]
    public async Task<IActionResult> CreatePayment(
        long teacherSubscriptionId,
        [FromBody] CreateSubscriptionPaymentRequest? request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        long paymentId = await _paymentService.CreatePaymentAsync(
            _connectionFactory,
            teacherSubscriptionId,
            cancellationToken,
            request?.TeacherPlanDiscountId);
        return StatusCode(StatusCodes.Status201Created, new { teacherSubscriptionPaymentId = paymentId });
    }

    [HttpPost("payments/{teacherSubscriptionPaymentId:long}/receipts")]
    [RequestSizeLimit(ReceiptImageProcessor.MaxInputBytes + 1024 * 1024)]
    public async Task<IActionResult> SubmitReceipt(
        long teacherSubscriptionPaymentId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        byte[] bytes = await FormFileHelper.ReadBytesAsync(file, ReceiptImageProcessor.MaxInputBytes, cancellationToken);
        long receiptId = await _paymentService.SubmitReceiptAsync(
            _connectionFactory,
            teacherSubscriptionPaymentId,
            bytes,
            file.ContentType,
            file.FileName,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { teacherSubscriptionPaymentReceiptId = receiptId });
    }

    [HttpPost("receipts/{receiptId:long}/review")]
    public async Task<IActionResult> ReviewReceipt(
        long receiptId,
        [FromBody] ReviewReceiptRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        bool reviewed = await _paymentService.ReviewReceiptAsync(
            _connectionFactory,
            receiptId,
            actorPersonId,
            request.Accept,
            request.ReviewNotes,
            cancellationToken);

        return reviewed ? NoContent() : NotFound(new { error = "Receipt not found." });
    }

    [HttpGet("payments/{teacherSubscriptionPaymentId:long}/receipts")]
    public async Task<ActionResult<List<ReceiptMetadataResponse>>> GetReceipts(
        long teacherSubscriptionPaymentId,
        CancellationToken cancellationToken)
    {
        List<TeacherSubscriptionPaymentReceipt> receipts = await _paymentService.GetReceiptsAsync(
            _connectionFactory,
            teacherSubscriptionPaymentId,
            cancellationToken);

        return Ok(receipts.Select(r => new ReceiptMetadataResponse(
            r.TeacherSubscriptionPaymentReceiptId,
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

    [HttpGet("/api/teacher-spaces/{teacherSpaceId:long}/quota")]
    public async Task<IActionResult> GetQuotaUsage(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);

        int students = await _quotaService.GetStudentUsageAsync(_connectionFactory, teacherSpaceId, cancellationToken);
        int courses = await _quotaService.GetCourseUsageAsync(_connectionFactory, teacherSpaceId, cancellationToken);
        int videos = await _quotaService.GetVideoUsageAsync(_connectionFactory, teacherSpaceId, cancellationToken);
        decimal storageGB = await _quotaService.GetStorageUsageGBAsync(_connectionFactory, teacherSpaceId, cancellationToken);

        decimal? maxStudents = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "MaxStudents", cancellationToken);
        decimal? maxCourses = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "MaxCourses", cancellationToken);
        decimal? maxVideos = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "MaxVideos", cancellationToken);
        decimal? maxStorageGB = await _quotaService.GetEffectiveLimitAsync(_connectionFactory, teacherSpaceId, "MaxStorageGB", cancellationToken);

        return Ok(new
        {
            students,
            maxStudents,
            courses,
            maxCourses,
            videos,
            maxVideos,
            storageGB,
            maxStorageGB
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
