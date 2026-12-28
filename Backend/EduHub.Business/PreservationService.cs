using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages annual TeacherSpace preservation records, proof submissions, and PlatformAdmin review.
/// </summary>
public class PreservationService
{
    private readonly AuthorizationService _authorizationService;

    public PreservationService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Creates the annual preservation requirement for a space with frozen price/grace snapshots.
    /// </summary>
    public async Task<long> CreateRecordAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long academicYearId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        AcademicYear? academicYear = await AcademicYear.GetByIdAsync(connectionFactory, academicYearId, cancellationToken: cancellationToken);
        if (space is null || academicYear is null)
        {
            throw new InvalidOperationException("The TeacherSpace or academic year does not exist.");
        }

        if (!academicYear.IsPreservationActive || academicYear.PreservationPrice is null)
        {
            throw new InvalidOperationException(
                "Preservation must be active with a configured price for this academic year.");
        }

        Person? teacher = await Person.GetByIdAsync(connectionFactory, space.OwnerPersonId, cancellationToken: cancellationToken);
        if (teacher is null)
        {
            throw new InvalidOperationException("The TeacherSpace owner does not exist.");
        }

        SpacePreservationRecord? existing =
            await SpacePreservationRecord.GetByTeacherSpaceAndAcademicYearAsync(
                connectionFactory,
                teacherSpaceId,
                academicYearId,
                cancellationToken: cancellationToken);
        if (existing is not null)
        {
            throw new InvalidOperationException("A preservation record already exists for this space and academic year.");
        }

        DateTime graceEndsAt = academicYear.EndDate.Date
            .AddDays(academicYear.PreservationGracePeriodDays);

        try
        {
            return await SpacePreservationRecord.InsertAsync(
                connectionFactory,
                new SpacePreservationRecord
                {
                    TeacherSpaceId = space.TeacherSpaceId,
                    TeacherSpaceIdSnapshot = space.TeacherSpaceId,
                    TeacherSpaceNameSnapshot = space.Name,
                    TeacherPersonIdSnapshot = teacher.PersonId,
                    TeacherNameSnapshot = teacher.FullName,
                    TeacherPhoneSnapshot = teacher.Phone,
                    AcademicYearId = academicYear.AcademicYearId,
                    PreservationPriceSnapshot = academicYear.PreservationPrice.Value,
                    GracePeriodDaysSnapshot = academicYear.PreservationGracePeriodDays,
                    GraceEndsAt = graceEndsAt,
                    Status = "Required"
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "A preservation record already exists for this space and academic year.",
                exception);
        }
    }

    /// <summary>
    /// Submits a new proof image for a preservation record. Older attempts remain stored.
    /// </summary>
    public async Task<long> SubmitReceiptAsync(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId,
        byte[] imageData,
        string imageContentType,
        string originalFileName,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        ProcessedReceiptImage processedImage = ReceiptImageProcessor.Process(imageData, imageContentType, originalFileName);

        SpacePreservationRecord? record =
            await SpacePreservationRecord.GetByIdAsync(connectionFactory, spacePreservationRecordId, cancellationToken: cancellationToken);
        if (record is null || record.Status == "Confirmed" || record.Status == "EligibleForDeletion")
        {
            throw new InvalidOperationException("Proofs cannot be submitted for this preservation status.");
        }

        PreservationReceiptSubmission? pendingReceipt =
            await PreservationReceiptSubmission.GetPendingByRecordIdAsync(
                connectionFactory,
                spacePreservationRecordId,
                cancellationToken: cancellationToken);
        if (pendingReceipt is not null)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        try
        {
            await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
            SpacePreservationRecord? currentRecord =
                await SpacePreservationRecord.GetByIdAsync(transaction, spacePreservationRecordId, cancellationToken: cancellationToken);
            if (currentRecord is null || currentRecord.Status == "Confirmed" || currentRecord.Status == "EligibleForDeletion")
            {
                throw new InvalidOperationException("Proofs cannot be submitted for this preservation status.");
            }

            long receiptId = await PreservationReceiptSubmission.InsertAsync(
                transaction,
                new PreservationReceiptSubmission
                {
                    SpacePreservationRecordId = spacePreservationRecordId,
                    ImageData = processedImage.ImageData,
                    ImageContentType = processedImage.ImageContentType,
                    OriginalFileName = processedImage.OriginalFileName,
                    Status = "Pending"
                }, cancellationToken: cancellationToken);

            currentRecord.Status = "PendingReview";
            await SpacePreservationRecord.UpdateAsync(transaction, currentRecord, cancellationToken: cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return receiptId;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("A receipt is already waiting for review.", exception);
        }
    }

    /// <summary>
    /// Reviews a preservation proof. Acceptance confirms preservation; rejection returns the
    /// record to Required or Overdue based on its grace deadline.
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
            throw new UnauthorizedAccessException("Only PlatformAdmin can review preservation receipts.");
        }

        PreservationReceiptSubmission? receipt =
            await PreservationReceiptSubmission.GetByIdAsync(connectionFactory, receiptId, cancellationToken: cancellationToken);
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

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        PreservationReceiptSubmission? currentReceipt =
            await PreservationReceiptSubmission.GetByIdAsync(transaction, receiptId, cancellationToken: cancellationToken);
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
        await PreservationReceiptSubmission.UpdateAsync(transaction, currentReceipt, cancellationToken: cancellationToken);

        SpacePreservationRecord? currentRecord =
            await SpacePreservationRecord.GetByIdAsync(transaction, currentReceipt.SpacePreservationRecordId, cancellationToken: cancellationToken);
        if (currentRecord is not null)
        {
            if (accept)
            {
                currentRecord.Status = "Confirmed";
                currentRecord.ConfirmedAt = reviewedAt;
            }
            else
            {
                currentRecord.Status = reviewedAt > currentRecord.GraceEndsAt ? "EligibleForDeletion" : "Required";
                currentRecord.ConfirmedAt = null;
            }

            await SpacePreservationRecord.UpdateAsync(transaction, currentRecord, cancellationToken: cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    /// <summary>
    /// Marks a Required record Overdue after its grace deadline. Never deletes space data.
    /// </summary>
    public async Task<bool> RefreshOverdueStatusAsync(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        SpacePreservationRecord? record =
            await SpacePreservationRecord.GetByIdAsync(connectionFactory, spacePreservationRecordId, cancellationToken: cancellationToken);
        if (record is null || record.Status != "Required")
        {
            return false;
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (now <= record.GraceEndsAt)
        {
            return false;
        }

        record.Status = "Overdue";
        return await SpacePreservationRecord.UpdateAsync(connectionFactory, record, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// After the preservation grace period has ended without confirmation, marks the
    /// record EligibleForDeletion. Actual cleanup is a separate reviewed process.
    /// </summary>
    public async Task<bool> MarkEligibleForDeletionIfNeededAsync(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        SpacePreservationRecord? record =
            await SpacePreservationRecord.GetByIdAsync(connectionFactory, spacePreservationRecordId, cancellationToken: cancellationToken);
        if (record is null ||
            (record.Status != "Required" && record.Status != "Overdue"))
        {
            return false;
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (now <= record.GraceEndsAt)
        {
            return false;
        }

        record.Status = "EligibleForDeletion";
        return await SpacePreservationRecord.UpdateAsync(connectionFactory, record, cancellationToken: cancellationToken);
    }

    public async Task<List<SpacePreservationRecord>> GetBySpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await SpacePreservationRecord.GetByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            cancellationToken: cancellationToken);
    }

    public async Task<List<PreservationReceiptSubmission>> GetReceiptsAsync(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await PreservationReceiptSubmission.GetByRecordIdAsync(
            connectionFactory,
            spacePreservationRecordId,
            cancellationToken: cancellationToken);
    }
}
