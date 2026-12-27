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
    public long CreateRecord(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long academicYearId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        AcademicYear? academicYear = AcademicYear.GetById(connectionFactory, academicYearId);
        if (space is null || academicYear is null)
        {
            throw new InvalidOperationException("The TeacherSpace or academic year does not exist.");
        }

        if (!academicYear.IsPreservationActive || academicYear.PreservationPrice is null)
        {
            throw new InvalidOperationException(
                "Preservation must be active with a configured price for this academic year.");
        }

        Person? teacher = Person.GetById(connectionFactory, space.OwnerPersonId);
        if (teacher is null)
        {
            throw new InvalidOperationException("The TeacherSpace owner does not exist.");
        }

        bool exists = SpacePreservationRecord.GetAll(connectionFactory).Any(record =>
            record.TeacherSpaceIdSnapshot == teacherSpaceId &&
            record.AcademicYearId == academicYearId);
        if (exists)
        {
            throw new InvalidOperationException("A preservation record already exists for this space and academic year.");
        }

        DateTime graceEndsAt = academicYear.EndDate.Date
            .AddDays(academicYear.PreservationGracePeriodDays);

        return SpacePreservationRecord.Insert(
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
            });
    }

    /// <summary>
    /// Submits a new proof image for a preservation record. Older attempts remain stored.
    /// </summary>
    public long SubmitReceipt(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId,
        byte[] imageData,
        string imageContentType,
        string originalFileName)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (imageData is null || imageData.Length == 0)
        {
            throw new ArgumentException("Receipt image is required.", nameof(imageData));
        }

        SpacePreservationRecord? record =
            SpacePreservationRecord.GetById(connectionFactory, spacePreservationRecordId);
        if (record is null || record.Status == "Confirmed" || record.Status == "EligibleForDeletion")
        {
            throw new InvalidOperationException("Proofs cannot be submitted for this preservation status.");
        }

        bool pendingExists = PreservationReceiptSubmission.GetAll(connectionFactory).Any(receipt =>
            receipt.SpacePreservationRecordId == spacePreservationRecordId &&
            receipt.Status == "Pending");
        if (pendingExists)
        {
            throw new InvalidOperationException("A receipt is already waiting for review.");
        }

        ValidateReceiptMetadata(imageContentType, originalFileName);

        long receiptId = PreservationReceiptSubmission.Insert(
            connectionFactory,
            new PreservationReceiptSubmission
            {
                SpacePreservationRecordId = spacePreservationRecordId,
                ImageData = imageData,
                ImageContentType = imageContentType.Trim(),
                OriginalFileName = originalFileName.Trim(),
                Status = "Pending"
            });

        record.Status = "PendingReview";
        SpacePreservationRecord.Update(connectionFactory, record);
        return receiptId;
    }

    /// <summary>
    /// Reviews a preservation proof. Acceptance confirms preservation; rejection returns the
    /// record to Required or Overdue based on its grace deadline.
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
            throw new UnauthorizedAccessException("Only PlatformAdmin can review preservation receipts.");
        }

        PreservationReceiptSubmission? receipt =
            PreservationReceiptSubmission.GetById(connectionFactory, receiptId);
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
        string? cleanNotes = string.IsNullOrWhiteSpace(reviewNotes) ? null : reviewNotes.Trim();

        receipt.Status = accept ? "Accepted" : "Rejected";
        receipt.ReviewedByPersonId = reviewerPersonId;
        receipt.ReviewerNameSnapshot = reviewer.FullName;
        receipt.ReviewedAt = reviewedAt;
        receipt.ReviewNotes = cleanNotes;
        receipt.ImageDeleteAfter = reviewedAt.AddDays(7);
        PreservationReceiptSubmission.Update(connectionFactory, receipt);

        SpacePreservationRecord? record =
            SpacePreservationRecord.GetById(connectionFactory, receipt.SpacePreservationRecordId);
        if (record is not null)
        {
            if (accept)
            {
                record.Status = "Confirmed";
                record.ConfirmedAt = reviewedAt;
            }
            else
            {
                record.Status = reviewedAt > record.GraceEndsAt ? "EligibleForDeletion" : "Required";
                record.ConfirmedAt = null;
            }

            SpacePreservationRecord.Update(connectionFactory, record);
        }

        return true;
    }

    /// <summary>
    /// Marks a Required record Overdue after its grace deadline. Never deletes space data.
    /// </summary>
    public bool RefreshOverdueStatus(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        SpacePreservationRecord? record =
            SpacePreservationRecord.GetById(connectionFactory, spacePreservationRecordId);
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
        return SpacePreservationRecord.Update(connectionFactory, record);
    }

    /// <summary>
    /// After the preservation grace period has ended without confirmation, marks the
    /// record EligibleForDeletion. Actual cleanup is a separate reviewed process.
    /// </summary>
    public bool MarkEligibleForDeletionIfNeeded(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        SpacePreservationRecord? record =
            SpacePreservationRecord.GetById(connectionFactory, spacePreservationRecordId);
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
        return SpacePreservationRecord.Update(connectionFactory, record);
    }

    public List<SpacePreservationRecord> GetBySpace(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return SpacePreservationRecord.GetAll(connectionFactory)
            .Where(record => record.TeacherSpaceIdSnapshot == teacherSpaceId)
            .OrderByDescending(record => record.CreatedAt)
            .ToList();
    }

    public List<PreservationReceiptSubmission> GetReceipts(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return PreservationReceiptSubmission.GetAll(connectionFactory)
            .Where(receipt => receipt.SpacePreservationRecordId == spacePreservationRecordId)
            .OrderByDescending(receipt => receipt.SubmittedAt)
            .ToList();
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
