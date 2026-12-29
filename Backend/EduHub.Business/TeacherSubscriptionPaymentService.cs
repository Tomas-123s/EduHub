using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages teacher subscription payments, proof receipts, and PlatformAdmin review.
/// </summary>
public class TeacherSubscriptionPaymentService
{
    private readonly AuthorizationService _authorizationService;
    private readonly TeacherPlanDiscountService _planDiscountService;

    public TeacherSubscriptionPaymentService(
        AuthorizationService authorizationService,
        TeacherPlanDiscountService planDiscountService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        ArgumentNullException.ThrowIfNull(planDiscountService);
        _authorizationService = authorizationService;
        _planDiscountService = planDiscountService;
    }

    /// <summary>
    /// Creates a Pending payment snapshot for a subscription.
    /// </summary>
    public async Task<long> CreatePaymentAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default,
        long? teacherPlanDiscountId = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        await using DatabaseTransaction transaction =
            await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

        TeacherSubscription? subscription = await TeacherSubscription.GetByIdAsync(
            transaction,
            teacherSubscriptionId,
            cancellationToken);
        if (subscription is null)
        {
            throw new InvalidOperationException("The subscription does not exist.");
        }

        TeacherSubscriptionPayment? existingPayment =
            await TeacherSubscriptionPayment.GetNonCancelledByTeacherSubscriptionIdAsync(
                transaction,
                teacherSubscriptionId,
                cancellationToken);
        if (existingPayment is not null)
        {
            throw new InvalidOperationException("This subscription already has a payment record.");
        }

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(
            transaction,
            subscription.TeacherSpaceId,
            cancellationToken);
        TeacherPlan? plan = await TeacherPlan.GetByIdAsync(
            transaction,
            subscription.TeacherPlanId,
            cancellationToken);
        Person? teacher = space is null
            ? null
            : await Person.GetByIdAsync(transaction, space.OwnerPersonId, cancellationToken);
        if (space is null || plan is null || teacher is null)
        {
            throw new InvalidOperationException("Subscription snapshot data is incomplete.");
        }

        TeacherPlanDiscount? appliedDiscount = null;
        decimal discountAmount = 0m;
        if (teacherPlanDiscountId.HasValue)
        {
            (appliedDiscount, discountAmount) = await _planDiscountService.ValidateAndCalculateAsync(
                transaction,
                teacherPlanDiscountId.Value,
                plan.TeacherPlanId,
                space.TeacherSpaceId,
                plan.Price,
                DateTime.UtcNow,
                cancellationToken);
        }

        long paymentId = await TeacherSubscriptionPayment.InsertAsync(
            transaction,
            new TeacherSubscriptionPayment
            {
                TeacherSubscriptionId = subscription.TeacherSubscriptionId,
                SubscriptionIdSnapshot = subscription.TeacherSubscriptionId,
                TeacherSpaceIdSnapshot = space.TeacherSpaceId,
                TeacherPersonIdSnapshot = teacher.PersonId,
                TeacherNameSnapshot = teacher.FullName,
                TeacherPhoneSnapshot = teacher.Phone,
                PlanNameSnapshot = plan.Name,
                AmountSnapshot = plan.Price - discountAmount,
                AppliedDiscountId = appliedDiscount?.TeacherPlanDiscountId,
                OriginalAmountSnapshot = plan.Price,
                DiscountTypeSnapshot = appliedDiscount?.DiscountType,
                DiscountValueSnapshot = appliedDiscount?.DiscountValue,
                DiscountAmountSnapshot = discountAmount,
                Status = "Pending"
            }, cancellationToken);

        await transaction.CommitAsync(cancellationToken);
        return paymentId;
    }

    /// <summary>
    /// Adds a new Pending proof receipt. Older attempts are kept.
    /// </summary>
    public async Task<long> SubmitReceiptAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionPaymentId,
        byte[] imageData,
        string imageContentType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        ProcessedReceiptImage processedImage = ReceiptImageProcessor.Process(imageData, imageContentType, originalFileName);

        TeacherSubscriptionPayment? payment =
            await TeacherSubscriptionPayment.GetByIdAsync(connectionFactory, teacherSubscriptionPaymentId, cancellationToken: cancellationToken);
        if (payment is null || payment.Status != "Pending")
        {
            throw new InvalidOperationException("Receipts can only be submitted for a Pending payment.");
        }

        TeacherSubscriptionPaymentReceipt? pendingReceipt =
            await TeacherSubscriptionPaymentReceipt.GetPendingByTeacherSubscriptionPaymentIdAsync(
                connectionFactory,
                teacherSubscriptionPaymentId,
                cancellationToken: cancellationToken);
        if (pendingReceipt is not null)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        try
        {
            return await TeacherSubscriptionPaymentReceipt.InsertAsync(
                connectionFactory,
                new TeacherSubscriptionPaymentReceipt
                {
                    TeacherSubscriptionPaymentId = teacherSubscriptionPaymentId,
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
    /// Reviews a pending receipt. Acceptance confirms the payment and activates a Pending subscription.
    /// The image becomes eligible for deletion seven days after review.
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

        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, reviewerPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can review subscription receipts.");
        }

        TeacherSubscriptionPaymentReceipt? receipt =
            await TeacherSubscriptionPaymentReceipt.GetByIdAsync(connectionFactory, receiptId, cancellationToken: cancellationToken);
        if (receipt is null)
        {
            return false;
        }

        if (receipt.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
        }

        Person? reviewer = await Person.GetByIdAsync(connectionFactory, reviewerPersonId, cancellationToken: cancellationToken);
        if (reviewer is null)
        {
            throw new InvalidOperationException("The reviewer does not exist.");
        }

        string? cleanNotes = InputValidator.OptionalText(reviewNotes, nameof(reviewNotes), 1000);

        try
        {
            await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
            TeacherSubscriptionPaymentReceipt? currentReceipt =
                await TeacherSubscriptionPaymentReceipt.GetByIdAsync(transaction, receiptId, cancellationToken: cancellationToken);
            if (currentReceipt is null)
            {
                await transaction.RollbackAsync(cancellationToken);
                return false;
            }

            if (currentReceipt.Status != "Pending")
            {
                throw new InvalidOperationException("Only a Pending receipt can be reviewed.");
            }

            DateTime reviewedAt = DateTime.UtcNow;
            currentReceipt.Status = accept ? "Accepted" : "Rejected";
            currentReceipt.ReviewedByPersonId = reviewerPersonId;
            currentReceipt.ReviewerNameSnapshot = reviewer.FullName;
            currentReceipt.ReviewedAt = reviewedAt;
            currentReceipt.ReviewNotes = cleanNotes;
            currentReceipt.ImageDeleteAfter = reviewedAt.AddDays(7);
            await TeacherSubscriptionPaymentReceipt.UpdateAsync(transaction, currentReceipt, cancellationToken: cancellationToken);

            TeacherSubscriptionPayment? payment =
                await TeacherSubscriptionPayment.GetByIdAsync(transaction, currentReceipt.TeacherSubscriptionPaymentId, cancellationToken: cancellationToken);
            if (payment is not null && payment.Status == "Pending")
            {
                if (accept)
                {
                    payment.Status = "Confirmed";
                    payment.ConfirmedAt = reviewedAt;
                }

                await TeacherSubscriptionPayment.UpdateAsync(transaction, payment, cancellationToken: cancellationToken);

                if (accept && payment.TeacherSubscriptionId is not null)
                {
                    await ActivatePendingSubscriptionAsync(transaction, payment.TeacherSubscriptionId.Value, cancellationToken);
                }
            }

            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.", exception);
        }
    }

    public async Task<List<TeacherSubscriptionPaymentReceipt>> GetReceiptsAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionPaymentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSubscriptionPaymentReceipt.GetByTeacherSubscriptionPaymentIdAsync(
            connectionFactory,
            teacherSubscriptionPaymentId,
            cancellationToken: cancellationToken);
    }

    private static async Task ActivatePendingSubscriptionAsync(
        DatabaseTransaction transaction,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        TeacherSubscription? subscription =
            await TeacherSubscription.GetByIdAsync(transaction, teacherSubscriptionId, cancellationToken: cancellationToken);
        if (subscription is null || subscription.Status != "Pending")
        {
            return;
        }

        TeacherSubscription? otherActive = await TeacherSubscription.GetActiveByTeacherSpaceIdExcludingAsync(
            transaction,
            subscription.TeacherSpaceId,
            subscription.TeacherSubscriptionId,
            cancellationToken: cancellationToken);
        if (otherActive is not null)
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.");
        }

        subscription.Status = "Active";
        await TeacherSubscription.UpdateAsync(transaction, subscription, cancellationToken: cancellationToken);
    }
}
