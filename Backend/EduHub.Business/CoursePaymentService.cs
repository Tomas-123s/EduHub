using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Creates student course payment snapshots, handles offline cash confirmation,
/// stores payment proof attempts, and applies teacher review decisions.
/// </summary>
public class CoursePaymentService
{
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
    public long CreatePayment(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        string paymentMethod,
        long? discountId = null,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CourseEnrollment? enrollment = CourseEnrollment.GetById(connectionFactory, courseEnrollmentId);
        if (enrollment is null || enrollment.Status != "Pending")
        {
            throw new InvalidOperationException("Payments can only be created for a Pending enrollment.");
        }

        bool paymentExists = CoursePayment.GetAll(connectionFactory)
            .Any(payment => payment.CourseEnrollmentId == courseEnrollmentId);
        if (paymentExists)
        {
            throw new InvalidOperationException("This enrollment already has a payment record.");
        }

        bool methodMatches = enrollment.Mode == "Online"
            ? paymentMethod == "Fawry" || paymentMethod == "VodafoneCash"
            : paymentMethod == "Cash";
        if (!methodMatches)
        {
            throw new ArgumentException(
                enrollment.Mode == "Online"
                    ? "Online enrollment requires Fawry or VodafoneCash."
                    : "Offline enrollment requires Cash.",
                nameof(paymentMethod));
        }

        Course? course = Course.GetById(connectionFactory, enrollment.CourseId);
        SpaceMember? member = SpaceMember.GetById(connectionFactory, enrollment.SpaceMemberId);
        if (course is null || course.IsDeleted || member is null)
        {
            throw new InvalidOperationException("Enrollment course or member data is missing.");
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, course.TeacherSpaceId);
        Person? teacher = space is null ? null : Person.GetById(connectionFactory, space.OwnerPersonId);
        Person? student = Person.GetById(connectionFactory, member.PersonId);
        if (space is null || teacher is null || student is null ||
            StudentProfile.GetById(connectionFactory, student.PersonId) is null)
        {
            throw new InvalidOperationException("Payment snapshot data is incomplete.");
        }

        decimal originalPrice = course.OriginalPrice;
        decimal discountAmount = 0m;
        Discount? appliedDiscount = null;
        if (discountId is not null)
        {
            appliedDiscount = Discount.GetById(connectionFactory, discountId.Value);
            if (appliedDiscount is null)
            {
                throw new InvalidOperationException("The applied discount does not exist.");
            }

            discountAmount = _discountService.CalculateDiscount(
                connectionFactory,
                discountId.Value,
                course.CourseId,
                originalPrice,
                atUtc);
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
            PaymentMethod = paymentMethod,
            Status = "Pending"
        };

        return CoursePayment.Insert(connectionFactory, payment);
    }

    /// <summary>
    /// Records teacher confirmation of an Offline Cash payment and activates the enrollment.
    /// </summary>
    public bool ConfirmOfflineCash(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        long teacherPersonId,
        string? notes = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CoursePayment? payment = CoursePayment.GetById(connectionFactory, coursePaymentId);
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

        if (!_authorizationService.IsSpaceOwner(connectionFactory, payment.TeacherSpaceIdSnapshot, teacherPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can confirm this payment.");
        }

        Person? teacher = Person.GetById(connectionFactory, teacherPersonId);
        if (teacher is null)
        {
            throw new InvalidOperationException("The teacher does not exist.");
        }

        if (notes is not null && notes.Length > 1000)
        {
            throw new ArgumentException("Review notes must be 1000 characters or fewer.", nameof(notes));
        }

        DateTime confirmedAt = DateTime.UtcNow;
        payment.Status = "Confirmed";
        payment.ConfirmedAt = confirmedAt;
        payment.ReviewedByPersonId = teacherPersonId;
        payment.ReviewerNameSnapshot = teacher.FullName;
        payment.ReviewNotes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim();
        CoursePayment.Update(connectionFactory, payment);

        if (payment.CourseEnrollmentId is not null)
        {
            ActivateEnrollment(connectionFactory, payment.CourseEnrollmentId.Value);
        }

        return true;
    }

    /// <summary>
    /// Adds a new Pending proof receipt for an online payment. Older attempts remain stored.
    /// </summary>
    public long SubmitReceipt(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        byte[] imageData,
        string imageContentType,
        string originalFileName)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (imageData is null || imageData.Length == 0)
        {
            throw new ArgumentException("Receipt image is required.", nameof(imageData));
        }

        CoursePayment? payment = CoursePayment.GetById(connectionFactory, coursePaymentId);
        if (payment is null || payment.Status != "Pending")
        {
            throw new InvalidOperationException("Proofs can only be submitted for a Pending payment.");
        }

        bool pendingExists = CoursePaymentReceipt.GetAll(connectionFactory).Any(receipt =>
            receipt.CoursePaymentId == coursePaymentId && receipt.Status == "Pending");
        if (pendingExists)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        ValidateReceiptMetadata(imageContentType, originalFileName);

        return CoursePaymentReceipt.Insert(
            connectionFactory,
            new CoursePaymentReceipt
            {
                CoursePaymentId = coursePaymentId,
                ImageData = imageData,
                ImageContentType = imageContentType.Trim(),
                OriginalFileName = originalFileName.Trim(),
                Status = "Pending"
            });
    }

    /// <summary>
    /// Applies the teacher's review. Acceptance confirms the payment and activates the enrollment.
    /// The receipt image becomes deletable seven days after review.
    /// </summary>
    public bool ReviewReceipt(
        DatabaseConnectionFactory connectionFactory,
        long receiptId,
        long reviewerPersonId,
        bool accept,
        string? reviewNotes = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CoursePaymentReceipt? receipt = CoursePaymentReceipt.GetById(connectionFactory, receiptId);
        if (receipt is null)
        {
            return false;
        }

        if (receipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
        }

        CoursePayment? payment = CoursePayment.GetById(connectionFactory, receipt.CoursePaymentId);
        if (payment is null)
        {
            throw new InvalidOperationException("The receipt's payment does not exist.");
        }

        if (!_authorizationService.IsSpaceOwner(connectionFactory, payment.TeacherSpaceIdSnapshot, reviewerPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can review this payment.");
        }

        Person? reviewer = Person.GetById(connectionFactory, reviewerPersonId);
        if (reviewer is null)
        {
            throw new InvalidOperationException("The reviewer does not exist.");
        }

        if (reviewNotes is not null && reviewNotes.Length > 1000)
        {
            throw new ArgumentException("Review notes must be 1000 characters or fewer.", nameof(reviewNotes));
        }

        DateTime reviewedAt = DateTime.UtcNow;
        string? cleanNotes = string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim();

        receipt.Status = accept ? "Accepted" : "Rejected";
        receipt.ReviewedByPersonId = reviewerPersonId;
        receipt.ReviewerNameSnapshot = reviewer.FullName;
        receipt.ReviewedAt = reviewedAt;
        receipt.ReviewNotes = cleanNotes;
        receipt.ImageDeleteAfter = reviewedAt.AddDays(7);
        CoursePaymentReceipt.Update(connectionFactory, receipt);

        payment.ReviewedByPersonId = reviewerPersonId;
        payment.ReviewerNameSnapshot = reviewer.FullName;
        payment.ReviewNotes = cleanNotes;
        if (accept)
        {
            payment.Status = "Confirmed";
            payment.ConfirmedAt = reviewedAt;
        }

        CoursePayment.Update(connectionFactory, payment);

        if (accept && payment.CourseEnrollmentId is not null)
        {
            ActivateEnrollment(connectionFactory, payment.CourseEnrollmentId.Value);
        }

        return true;
    }

    public List<CoursePaymentReceipt> GetReceipts(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return CoursePaymentReceipt.GetAll(connectionFactory)
            .Where(receipt => receipt.CoursePaymentId == coursePaymentId)
            .OrderByDescending(receipt => receipt.SubmittedAt)
            .ToList();
    }

    private static void ActivateEnrollment(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId)
    {
        CourseEnrollment? enrollment = CourseEnrollment.GetById(connectionFactory, courseEnrollmentId);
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
        CourseEnrollment.Update(connectionFactory, enrollment);
    }

    private static void ValidateReceiptMetadata(string imageContentType, string originalFileName)
    {
        if (string.IsNullOrWhiteSpace(imageContentType) || imageContentType.Trim().Length > 100)
        {
            throw new ArgumentException("Image content type is required and must be 100 characters or fewer.", nameof(imageContentType));
        }

        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Trim().Length > 255)
        {
            throw new ArgumentException("Original file name is required and must be 255 characters or fewer.", nameof(originalFileName));
        }
    }
}
