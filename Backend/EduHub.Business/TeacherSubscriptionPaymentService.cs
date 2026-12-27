using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages teacher subscription payments, proof receipts, and PlatformAdmin review.
/// </summary>
public class TeacherSubscriptionPaymentService
{
    private readonly AuthorizationService _authorizationService;

    public TeacherSubscriptionPaymentService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Creates a Pending payment snapshot for a subscription.
    /// </summary>
    public long CreatePayment(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSubscription? subscription = TeacherSubscription.GetById(connectionFactory, teacherSubscriptionId);
        if (subscription is null)
        {
            throw new InvalidOperationException("The subscription does not exist.");
        }

        bool alreadyHasPayment = TeacherSubscriptionPayment.GetAll(connectionFactory).Any(payment =>
            payment.TeacherSubscriptionId == teacherSubscriptionId &&
            payment.Status != "Cancelled");
        if (alreadyHasPayment)
        {
            throw new InvalidOperationException("This subscription already has a payment record.");
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, subscription.TeacherSpaceId);
        TeacherPlan? plan = TeacherPlan.GetById(connectionFactory, subscription.TeacherPlanId);
        Person? teacher = space is null ? null : Person.GetById(connectionFactory, space.OwnerPersonId);
        if (space is null || plan is null || teacher is null)
        {
            throw new InvalidOperationException("Subscription snapshot data is incomplete.");
        }

        return TeacherSubscriptionPayment.Insert(
            connectionFactory,
            new TeacherSubscriptionPayment
            {
                TeacherSubscriptionId = subscription.TeacherSubscriptionId,
                SubscriptionIdSnapshot = subscription.TeacherSubscriptionId,
                TeacherSpaceIdSnapshot = space.TeacherSpaceId,
                TeacherPersonIdSnapshot = teacher.PersonId,
                TeacherNameSnapshot = teacher.FullName,
                TeacherPhoneSnapshot = teacher.Phone,
                PlanNameSnapshot = plan.Name,
                AmountSnapshot = plan.Price,
                Status = "Pending"
            });
    }

    /// <summary>
    /// Adds a new Pending proof receipt. Older attempts are kept.
    /// </summary>
    public long SubmitReceipt(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionPaymentId,
        byte[] imageData,
        string imageContentType,
        string originalFileName)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        if (imageData is null || imageData.Length == 0)
        {
            throw new ArgumentException("Receipt image is required.", nameof(imageData));
        }

        TeacherSubscriptionPayment? payment =
            TeacherSubscriptionPayment.GetById(connectionFactory, teacherSubscriptionPaymentId);
        if (payment is null || payment.Status != "Pending")
        {
            throw new InvalidOperationException("Receipts can only be submitted for a Pending payment.");
        }

        bool pendingExists = TeacherSubscriptionPaymentReceipt.GetAll(connectionFactory).Any(receipt =>
            receipt.TeacherSubscriptionPaymentId == teacherSubscriptionPaymentId &&
            receipt.Status == "Pending");
        if (pendingExists)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        ValidateReceiptMetadata(imageContentType, originalFileName);

        return TeacherSubscriptionPaymentReceipt.Insert(
            connectionFactory,
            new TeacherSubscriptionPaymentReceipt
            {
                TeacherSubscriptionPaymentId = teacherSubscriptionPaymentId,
                ImageData = imageData,
                ImageContentType = imageContentType.Trim(),
                OriginalFileName = originalFileName.Trim(),
                Status = "Pending"
            });
    }

    /// <summary>
    /// Reviews a pending receipt. Acceptance confirms the payment and activates a Pending subscription.
    /// The image becomes eligible for deletion seven days after review.
    /// </summary>
    public bool ReviewReceipt(
        DatabaseConnectionFactory connectionFactory,
        long receiptId,
        long reviewerPersonId,
        bool accept,
        string? reviewNotes = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!_authorizationService.IsPlatformAdmin(connectionFactory, reviewerPersonId))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can review subscription receipts.");
        }

        TeacherSubscriptionPaymentReceipt? receipt =
            TeacherSubscriptionPaymentReceipt.GetById(connectionFactory, receiptId);
        if (receipt is null)
        {
            return false;
        }

        if (receipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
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
        receipt.Status = accept ? "Accepted" : "Rejected";
        receipt.ReviewedByPersonId = reviewerPersonId;
        receipt.ReviewerNameSnapshot = reviewer.FullName;
        receipt.ReviewedAt = reviewedAt;
        receipt.ReviewNotes = string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim();
        receipt.ImageDeleteAfter = reviewedAt.AddDays(7);
        TeacherSubscriptionPaymentReceipt.Update(connectionFactory, receipt);

        TeacherSubscriptionPayment? payment =
            TeacherSubscriptionPayment.GetById(connectionFactory, receipt.TeacherSubscriptionPaymentId);
        if (payment is not null && payment.Status == "Pending")
        {
            if (accept)
            {
                payment.Status = "Confirmed";
                payment.ConfirmedAt = reviewedAt;
            }

            TeacherSubscriptionPayment.Update(connectionFactory, payment);

            if (accept && payment.TeacherSubscriptionId is not null)
            {
                ActivatePendingSubscription(connectionFactory, payment.TeacherSubscriptionId.Value);
            }
        }

        return true;
    }

    public List<TeacherSubscriptionPaymentReceipt> GetReceipts(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionPaymentId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherSubscriptionPaymentReceipt.GetAll(connectionFactory)
            .Where(receipt => receipt.TeacherSubscriptionPaymentId == teacherSubscriptionPaymentId)
            .OrderByDescending(receipt => receipt.SubmittedAt)
            .ToList();
    }

    private static void ActivatePendingSubscription(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId)
    {
        TeacherSubscription? subscription =
            TeacherSubscription.GetById(connectionFactory, teacherSubscriptionId);
        if (subscription is null || subscription.Status != "Pending")
        {
            return;
        }

        bool otherActive = TeacherSubscription.GetAll(connectionFactory).Any(item =>
            item.TeacherSpaceId == subscription.TeacherSpaceId &&
            item.Status == "Active" &&
            item.TeacherSubscriptionId != subscription.TeacherSubscriptionId);
        if (otherActive)
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.");
        }

        subscription.Status = "Active";
        TeacherSubscription.Update(connectionFactory, subscription);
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
