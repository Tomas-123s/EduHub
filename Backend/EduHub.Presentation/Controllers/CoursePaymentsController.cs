using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/course-payments")]
[Authorize]
public class CoursePaymentsController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly CoursePaymentService _paymentService;
    private readonly DiscountService _discountService;
    private readonly ApiAccessHelper _accessHelper;
    private readonly PaymobIntentionService _paymob;

    public CoursePaymentsController(
        DatabaseConnectionFactory connectionFactory,
        CoursePaymentService paymentService,
        DiscountService discountService,
        ApiAccessHelper accessHelper,
        PaymobIntentionService paymob)
    {
        _connectionFactory = connectionFactory;
        _paymentService = paymentService;
        _discountService = discountService;
        _accessHelper = accessHelper;
        _paymob = paymob;
    }

    [HttpPost]
    public async Task<IActionResult> CreatePayment(
        [FromBody] CreateCoursePaymentRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureEnrollmentSelfOrPermissionAsync(
            _connectionFactory,
            request.CourseEnrollmentId,
            User.GetPersonId(),
            SpacePermissions.PaymentsReview,
            cancellationToken);

        _paymob.EnsureConfigured();
        string platformMerchantId = _paymob.GetPlatformMerchantId();
        CourseEnrollment enrollment = await CourseEnrollment.GetByIdAsync(
            _connectionFactory, request.CourseEnrollmentId, cancellationToken: cancellationToken)
            ?? throw new KeyNotFoundException("Course enrollment not found.");
        Course course = await Course.GetByIdAsync(
            _connectionFactory, enrollment.CourseId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Course was not found.");
        TeacherPaymentAccount teacherAccount = await TeacherPaymentAccount.GetByTeacherSpaceIdAsync(
            _connectionFactory, course.TeacherSpaceId, cancellationToken)
            ?? throw new InvalidOperationException("Teacher Paymob account is not configured yet.");
        if (!teacherAccount.IsActive)
            throw new InvalidOperationException("Teacher Paymob account is inactive.");

        long paymentId = await _paymentService.CreatePaymentAsync(
            _connectionFactory,
            request.CourseEnrollmentId,
            request.PaymentMethod,
            request.DiscountId,
            DateTime.UtcNow,
            cancellationToken);

        CoursePayment payment = await CoursePayment.GetByIdAsync(
            _connectionFactory, paymentId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Created course payment could not be loaded.");
        Person student = await Person.GetByIdAsync(
            _connectionFactory, payment.StudentPersonIdSnapshot, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Student account was not found.");
        PaymobCheckout checkout = await _paymob.CreateCourseCheckoutAsync(
            paymentId,
            payment.CourseTitleSnapshot,
            payment.FinalAmountSnapshot,
            payment.PlatformFeeAmountSnapshot ?? throw new InvalidOperationException("Platform fee snapshot is missing."),
            platformMerchantId,
            teacherAccount.MerchantAccountId,
            payment.StudentNameSnapshot,
            payment.StudentPhoneSnapshot,
            student.Email,
            cancellationToken);
        await PaymobPaymentOrderLink.SaveAsync(
            _connectionFactory, checkout.OrderId, "CoursePayment", paymentId, cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { coursePaymentId = paymentId, checkoutUrl = checkout.CheckoutUrl });
    }

    [HttpPost("{coursePaymentId:long}/confirm-cash")]
    public async Task<IActionResult> ConfirmOfflineCash(
        long coursePaymentId,
        [FromBody] ConfirmOfflineCashRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePaymentAccessAsync(
            _connectionFactory,
            coursePaymentId,
            actorPersonId,
            SpacePermissions.PaymentsReview,
            allowStudentSelf: false,
            cancellationToken);

        bool confirmed = await _paymentService.ConfirmOfflineCashAsync(
            _connectionFactory,
            coursePaymentId,
            actorPersonId,
            request.Notes,
            cancellationToken);

        return confirmed ? NoContent() : NotFound(new { error = "Course payment not found." });
    }

    [HttpPost("{coursePaymentId:long}/receipts")]
    [RequestSizeLimit(ReceiptImageProcessor.MaxInputBytes + 1024 * 1024)]
    public async Task<IActionResult> SubmitReceipt(
        long coursePaymentId,
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePaymentAccessAsync(
            _connectionFactory,
            coursePaymentId,
            User.GetPersonId(),
            SpacePermissions.PaymentsReview,
            allowStudentSelf: true,
            cancellationToken);

        byte[] bytes = await FormFileHelper.ReadBytesAsync(file, ReceiptImageProcessor.MaxInputBytes, cancellationToken);
        long receiptId = await _paymentService.SubmitReceiptAsync(
            _connectionFactory,
            coursePaymentId,
            bytes,
            file.ContentType,
            file.FileName,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { coursePaymentReceiptId = receiptId });
    }

    [HttpPost("receipts/{receiptId:long}/review")]
    public async Task<IActionResult> ReviewReceipt(
        long receiptId,
        [FromBody] ReviewReceiptRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePaymentReceiptAccessAsync(
            _connectionFactory,
            receiptId,
            actorPersonId,
            SpacePermissions.PaymentsReview,
            cancellationToken);

        bool reviewed = await _paymentService.ReviewReceiptAsync(
            _connectionFactory,
            receiptId,
            actorPersonId,
            request.Accept,
            request.ReviewNotes,
            cancellationToken);

        return reviewed ? NoContent() : NotFound(new { error = "Receipt not found." });
    }

    [HttpGet("{coursePaymentId:long}/receipts")]
    public async Task<ActionResult<List<ReceiptMetadataResponse>>> GetReceipts(
        long coursePaymentId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePaymentAccessAsync(
            _connectionFactory,
            coursePaymentId,
            User.GetPersonId(),
            SpacePermissions.PaymentsReview,
            allowStudentSelf: true,
            cancellationToken);

        List<CoursePaymentReceipt> receipts = await _paymentService.GetReceiptsAsync(
            _connectionFactory,
            coursePaymentId,
            cancellationToken);

        List<ReceiptMetadataResponse> result = receipts.Select(r => new ReceiptMetadataResponse(
            r.CoursePaymentReceiptId,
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
            r.ImageData is not null && r.ImageData.Length > 0)).ToList();

        return Ok(result);
    }

    [HttpGet("/api/teacher-spaces/{teacherSpaceId:long}/receipts")]
    public async Task<ActionResult<List<TeacherReceiptSummary>>> GetSpaceReceipts(
        long teacherSpaceId,
        [FromQuery] string? search = null,
        [FromQuery] string? status = null,
        CancellationToken cancellationToken = default)
    {
        await _accessHelper.EnsureSpacePermissionAsync(
            _connectionFactory,
            teacherSpaceId,
            User.GetPersonId(),
            SpacePermissions.PaymentsReview,
            cancellationToken);

        List<TeacherReceiptSummary> items = await _paymentService.GetReceiptsByTeacherSpaceAsync(
            _connectionFactory,
            teacherSpaceId,
            search,
            status,
            cancellationToken);

        return Ok(items);
    }

    [HttpGet("/api/teacher-spaces/{teacherSpaceId:long}/discounts")]
    public async Task<ActionResult<List<Discount>>> GetDiscounts(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.DiscountsManage, cancellationToken);

        return Ok(await _discountService.GetBySpaceAsync(_connectionFactory, teacherSpaceId, cancellationToken));
    }

    [HttpPost("/api/discounts")]
    public async Task<IActionResult> CreateDiscount(
        [FromBody] CreateDiscountRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(
            _connectionFactory, request.TeacherSpaceId, User.GetPersonId(), SpacePermissions.DiscountsManage, cancellationToken);

        long discountId = await _discountService.CreateAsync(
            _connectionFactory,
            request.TeacherSpaceId,
            request.Name,
            request.DiscountType,
            request.DiscountValue,
            request.StartsAt,
            request.ExpiresAt,
            request.IsActive,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { discountId });
    }

    [HttpPut("/api/discounts/{discountId:long}")]
    public async Task<IActionResult> UpdateDiscount(
        long discountId,
        [FromBody] UpdateDiscountRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureDiscountAccessAsync(
            _connectionFactory, discountId, User.GetPersonId(), SpacePermissions.DiscountsManage, cancellationToken);

        bool updated = await _discountService.UpdateAsync(
            _connectionFactory,
            discountId,
            request.Name,
            request.DiscountType,
            request.DiscountValue,
            request.StartsAt,
            request.ExpiresAt,
            request.IsActive,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Discount not found." });
    }

    [HttpPut("/api/discounts/{discountId:long}/active")]
    public async Task<IActionResult> SetDiscountActive(
        long discountId,
        [FromBody] SetActiveRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureDiscountAccessAsync(
            _connectionFactory, discountId, User.GetPersonId(), SpacePermissions.DiscountsManage, cancellationToken);

        bool updated = await _discountService.SetActiveAsync(
            _connectionFactory,
            discountId,
            request.IsActive,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Discount not found." });
    }

    [HttpPost("/api/discounts/{discountId:long}/courses/{courseId:long}")]
    public async Task<IActionResult> AddDiscountCourse(
        long discountId,
        long courseId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureDiscountAccessAsync(
            _connectionFactory, discountId, User.GetPersonId(), SpacePermissions.DiscountsManage, cancellationToken);

        bool added = await _discountService.AddCourseAsync(_connectionFactory, discountId, courseId, cancellationToken);
        return added ? NoContent() : BadRequest(new { error = "Course could not be added to discount." });
    }

    [HttpDelete("/api/discounts/{discountId:long}/courses/{courseId:long}")]
    public async Task<IActionResult> RemoveDiscountCourse(
        long discountId,
        long courseId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureDiscountAccessAsync(
            _connectionFactory, discountId, User.GetPersonId(), SpacePermissions.DiscountsManage, cancellationToken);

        bool removed = await _discountService.RemoveCourseAsync(_connectionFactory, discountId, courseId, cancellationToken);
        return removed ? NoContent() : NotFound(new { error = "Discount course mapping not found." });
    }
}
