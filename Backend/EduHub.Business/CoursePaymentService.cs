using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Creates student course payment snapshots, handles offline cash confirmation,
/// stores payment proof attempts, and applies teacher review decisions.
/// </summary>
public class CoursePaymentService
{
    private static readonly string[] OnlinePaymentMethods = { "Fawry", "VodafoneCash" };
    private static readonly string[] OfflinePaymentMethods = { "Cash" };

    private readonly DiscountService _discountService;
    private readonly AuthorizationService _authorizationService;

    public CoursePaymentService(
        DiscountService discountService,
        AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(discountService);
        ArgumentNullException.ThrowIfNull(authorizationService);
        _discountService = discountService;
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Creates the single Pending payment for a Pending enrollment with frozen price snapshots.
    /// </summary>
    public async Task<long> CreatePaymentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        string paymentMethod,
        long? discountId = null,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CourseEnrollment? enrollment = await CourseEnrollment.GetByIdAsync(connectionFactory, courseEnrollmentId, cancellationToken: cancellationToken);
        if (enrollment is null || enrollment.Status != "Pending")
        {
            throw new InvalidOperationException("Payments can only be created for a Pending enrollment.");
        }

        List<CoursePayment> existingPayments = await CoursePayment.GetByCourseEnrollmentIdAsync(
            connectionFactory,
            courseEnrollmentId,
            cancellationToken: cancellationToken);
        if (existingPayments.Count > 0)
        {
            throw new InvalidOperationException("This enrollment already has a payment record.");
        }

        string cleanPaymentMethod = InputValidator.RequireChoice(
            paymentMethod,
            enrollment.Mode == "Online" ? OnlinePaymentMethods : OfflinePaymentMethods,
            nameof(paymentMethod));

        Course? course = await Course.GetByIdAsync(connectionFactory, enrollment.CourseId, cancellationToken: cancellationToken);
        SpaceMember? member = await SpaceMember.GetByIdAsync(connectionFactory, enrollment.SpaceMemberId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted || member is null)
        {
            throw new InvalidOperationException("Enrollment course or member data is missing.");
        }

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, course.TeacherSpaceId, cancellationToken: cancellationToken);
        Person? teacher = space is null ? null : await Person.GetByIdAsync(connectionFactory, space.OwnerPersonId, cancellationToken: cancellationToken);
        Person? student = await Person.GetByIdAsync(connectionFactory, member.PersonId, cancellationToken: cancellationToken);
        if (space is null || teacher is null || student is null ||
            await StudentProfile.GetByIdAsync(connectionFactory, student.PersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("Payment snapshot data is incomplete.");
        }

        decimal originalPrice = course.OriginalPrice;
        decimal discountAmount = 0m;
        Discount? appliedDiscount = null;
        if (discountId is not null)
        {
            appliedDiscount = await Discount.GetByIdAsync(connectionFactory, discountId.Value, cancellationToken: cancellationToken);
            if (appliedDiscount is null)
            {
                throw new InvalidOperationException("The applied discount does not exist.");
            }

            discountAmount = await _discountService.CalculateDiscountAsync(
                connectionFactory,
                discountId.Value,
                course.CourseId,
                originalPrice,
                atUtc, cancellationToken: cancellationToken);
        }

        CoursePayment payment = new CoursePayment
        {
            CourseEnrollmentId = enrollment.CourseEnrollmentId,
            CourseEnrollmentIdSnapshot = enrollment.CourseEnrollmentId,
            CourseIdSnapshot = course.CourseId,
            CourseTitleSnapshot = course.Title,
            TeacherSpaceIdSnapshot = space.TeacherSpaceId,
            TeacherPersonIdSnapshot = teacher.PersonId,
            TeacherNameSnapshot = teacher.FullName,
            TeacherPhoneSnapshot = teacher.Phone,
            StudentPersonId = student.PersonId,
            StudentPersonIdSnapshot = student.PersonId,
            StudentNameSnapshot = student.FullName,
            StudentPhoneSnapshot = student.Phone,
            OriginalPriceSnapshot = originalPrice,
            AppliedDiscountId = appliedDiscount?.DiscountId,
            DiscountTypeSnapshot = appliedDiscount?.DiscountType,
            DiscountValueSnapshot = appliedDiscount?.DiscountValue,
            DiscountAmountSnapshot = discountAmount,
            FinalAmountSnapshot = originalPrice - discountAmount,
            PaymentMethod = cleanPaymentMethod,
            Status = "Pending"
        };

        try
        {
            return await CoursePayment.InsertAsync(connectionFactory, payment, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("This enrollment already has a payment record.", exception);
        }
    }

    /// <summary>
    /// Records teacher confirmation of an Offline Cash payment and activates the enrollment.
    /// </summary>
    public async Task<bool> ConfirmOfflineCashAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        long teacherPersonId,
        string? notes = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CoursePayment? payment = await CoursePayment.GetByIdAsync(connectionFactory, coursePaymentId, cancellationToken: cancellationToken);
        if (payment is null)
        {
            return false;
        }

        if (payment.PaymentMethod != "Cash")
        {
            throw new InvalidOperationException("Only Cash payments can be confirmed as offline cash.");
        }

        if (payment.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending payment can be confirmed.");
        }

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, payment.TeacherSpaceIdSnapshot, teacherPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can confirm this payment.");
        }

        Person? teacher = await Person.GetByIdAsync(connectionFactory, teacherPersonId, cancellationToken: cancellationToken);
        if (teacher is null)
        {
            throw new InvalidOperationException("The teacher does not exist.");
        }

        string? cleanNotes = InputValidator.OptionalText(notes, nameof(notes), 1000);

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        CoursePayment? currentPayment = await CoursePayment.GetByIdAsync(transaction, coursePaymentId, cancellationToken: cancellationToken);
        if (currentPayment is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (currentPayment.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending payment can be confirmed.");
        }

        DateTime confirmedAt = DateTime.UtcNow;
        currentPayment.Status = "Confirmed";
        currentPayment.ConfirmedAt = confirmedAt;
        currentPayment.ReviewedByPersonId = teacherPersonId;
        currentPayment.ReviewerNameSnapshot = teacher.FullName;
        currentPayment.ReviewNotes = cleanNotes;
        await CoursePayment.UpdateAsync(transaction, currentPayment, cancellationToken: cancellationToken);

        if (currentPayment.CourseEnrollmentId is not null)
        {
            await ActivateEnrollmentAsync(transaction, currentPayment.CourseEnrollmentId.Value, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Adds a new Pending proof receipt for an online payment. Older attempts remain stored.
    /// </summary>
    public async Task<long> SubmitReceiptAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        byte[] imageData,
        string imageContentType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        ProcessedReceiptImage processedImage = ReceiptImageProcessor.Process(imageData, imageContentType, originalFileName);

        CoursePayment? payment = await CoursePayment.GetByIdAsync(connectionFactory, coursePaymentId, cancellationToken: cancellationToken);
        if (payment is null || payment.Status != "Pending")
        {
            throw new InvalidOperationException("Proofs can only be submitted for a Pending payment.");
        }

        CoursePaymentReceipt? pendingReceipt = await CoursePaymentReceipt.GetPendingByCoursePaymentIdAsync(
            connectionFactory,
            coursePaymentId,
            cancellationToken: cancellationToken);
        if (pendingReceipt is not null)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        try
        {
            return await CoursePaymentReceipt.InsertAsync(
                connectionFactory,
                new CoursePaymentReceipt
                {
                    CoursePaymentId = coursePaymentId,
                    ImageData = processedImage.ImageData,
                    ImageContentType = processedImage.ImageContentType,
                    OriginalFileName = processedImage.OriginalFileName,
                    Status = "Pending"
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("A receipt is already waiting for review.", exception);
        }
    }

    /// <summary>
    /// Applies the teacher's review. Acceptance confirms the payment and activates the enrollment.
    /// The receipt image becomes deletable seven days after review.
    /// </summary>
    public async Task<bool> ReviewReceiptAsync(
        DatabaseConnectionFactory connectionFactory,
        long receiptId,
        long reviewerPersonId,
        bool accept,
        string? reviewNotes = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CoursePaymentReceipt? receipt = await CoursePaymentReceipt.GetByIdAsync(connectionFactory, receiptId, cancellationToken: cancellationToken);
        if (receipt is null)
        {
            return false;
        }

        if (receipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
        }

        CoursePayment? payment = await CoursePayment.GetByIdAsync(connectionFactory, receipt.CoursePaymentId, cancellationToken: cancellationToken);
        if (payment is null)
        {
            throw new InvalidOperationException("The receipt's payment does not exist.");
        }

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, payment.TeacherSpaceIdSnapshot, reviewerPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can review this payment.");
        }

        Person? reviewer = await Person.GetByIdAsync(connectionFactory, reviewerPersonId, cancellationToken: cancellationToken);
        if (reviewer is null)
        {
            throw new InvalidOperationException("The reviewer does not exist.");
        }

        string? cleanNotes = InputValidator.OptionalText(reviewNotes, nameof(reviewNotes), 1000);

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        CoursePaymentReceipt? currentReceipt = await CoursePaymentReceipt.GetByIdAsync(transaction, receiptId, cancellationToken: cancellationToken);
        if (currentReceipt is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (currentReceipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
        }

        CoursePayment? currentPayment = await CoursePayment.GetByIdAsync(transaction, currentReceipt.CoursePaymentId, cancellationToken: cancellationToken);
        if (currentPayment is null)
        {
            throw new InvalidOperationException("The receipt's payment does not exist.");
        }

        DateTime reviewedAt = DateTime.UtcNow;
        currentReceipt.Status = accept ? "Accepted" : "Rejected";
        currentReceipt.ReviewedByPersonId = reviewerPersonId;
        currentReceipt.ReviewerNameSnapshot = reviewer.FullName;
        currentReceipt.ReviewedAt = reviewedAt;
        currentReceipt.ReviewNotes = cleanNotes;
        currentReceipt.ImageDeleteAfter = reviewedAt.AddDays(7);
        await CoursePaymentReceipt.UpdateAsync(transaction, currentReceipt, cancellationToken: cancellationToken);

        currentPayment.ReviewedByPersonId = reviewerPersonId;
        currentPayment.ReviewerNameSnapshot = reviewer.FullName;
        currentPayment.ReviewNotes = cleanNotes;
        if (accept)
        {
            currentPayment.Status = "Confirmed";
            currentPayment.ConfirmedAt = reviewedAt;
        }

        await CoursePayment.UpdateAsync(transaction, currentPayment, cancellationToken: cancellationToken);

        if (accept && currentPayment.CourseEnrollmentId is not null)
        {
            await ActivateEnrollmentAsync(transaction, currentPayment.CourseEnrollmentId.Value, cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<List<CoursePaymentReceipt>> GetReceiptsAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await CoursePaymentReceipt.GetByCoursePaymentIdAsync(
            connectionFactory,
            coursePaymentId,
            cancellationToken: cancellationToken);
    }

    private static async Task ActivateEnrollmentAsync(
        DatabaseTransaction transaction,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        CourseEnrollment? enrollment = await CourseEnrollment.GetByIdAsync(transaction, courseEnrollmentId, cancellationToken: cancellationToken);
        if (enrollment is null)
        {
            throw new InvalidOperationException("The payment enrollment no longer exists.");
        }

        if (enrollment.Status == "Active")
        {
            return;
        }

        if (enrollment.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending enrollment can be activated after payment.");
        }

        enrollment.Status = "Active";
        enrollment.EndedAt = null;
        await CourseEnrollment.UpdateAsync(transaction, enrollment, cancellationToken: cancellationToken);
    }
}
