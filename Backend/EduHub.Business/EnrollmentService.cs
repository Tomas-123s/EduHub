using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages student course enrollments and their status transitions.
/// A new enrollment row is created when a student re-enrolls.
/// </summary>
public class EnrollmentService
{
    private static readonly string[] EnrollmentModes = { "Online", "Offline" };
    private static readonly string[] OpenStatuses = { "Pending", "Active" };

    private readonly CommissionSettingService _commissionSettingService;

    public EnrollmentService(CommissionSettingService commissionSettingService)
    {
        ArgumentNullException.ThrowIfNull(commissionSettingService);
        _commissionSettingService = commissionSettingService;
    }

    /// <summary>
    /// Creates a Pending enrollment. Only a confirmed course payment later activates access.
    /// The lifetime commission snapshot is created on the student's first enrollment.
    /// </summary>
    public async Task<long> EnrollAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long spaceMemberId,
        string mode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanMode = InputValidator.RequireChoice(mode, EnrollmentModes, nameof(mode));

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        if (!course.IsPublished)
        {
            throw new InvalidOperationException("Students can only enroll in a published course.");
        }

        SpaceMember? member = await SpaceMember.GetByIdAsync(connectionFactory, spaceMemberId, cancellationToken: cancellationToken);
        if (member is null || member.Status != "Active" || member.TeacherSpaceId != course.TeacherSpaceId)
        {
            throw new InvalidOperationException(
                "Enrollment requires an Active membership in the course's TeacherSpace.");
        }

        if (await StudentProfile.GetByIdAsync(connectionFactory, member.PersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("Only a student member can enroll in a course.");
        }

        if (await _commissionSettingService.GetCurrentAsync(connectionFactory, courseId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The course has no current commission setting.");
        }

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

        List<CourseEnrollment> pairEnrollments = await CourseEnrollment.GetByCourseAndSpaceMemberAsync(
            transaction,
            courseId,
            spaceMemberId,
            cancellationToken: cancellationToken);
        bool duplicateOpenEnrollment = pairEnrollments.Any(enrollment =>
            OpenStatuses.Contains(enrollment.Status, StringComparer.Ordinal));
        if (duplicateOpenEnrollment)
        {
            throw new InvalidOperationException("The student already has a Pending or Active enrollment in this course.");
        }

        long enrollmentId = await CourseEnrollment.InsertAsync(
            transaction,
            new CourseEnrollment
            {
                CourseId = courseId,
                SpaceMemberId = spaceMemberId,
                Mode = cleanMode,
                Status = "Pending"
            }, cancellationToken: cancellationToken);

        await _commissionSettingService.RecordFirstEnrollmentAsync(transaction, enrollmentId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return enrollmentId;
    }

    /// <summary>
    /// Activates a Pending enrollment after its payment is confirmed.
    /// </summary>
    public async Task<bool> ActivateAfterConfirmedPaymentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CourseEnrollment? enrollment = await CourseEnrollment.GetByIdAsync(connectionFactory, courseEnrollmentId, cancellationToken: cancellationToken);
        if (enrollment is null)
        {
            return false;
        }

        if (enrollment.Status == "Active")
        {
            return true;
        }

        if (enrollment.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending enrollment can be activated.");
        }

        enrollment.Status = "Active";
        enrollment.EndedAt = null;
        try
        {
            return await CourseEnrollment.UpdateAsync(connectionFactory, enrollment, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "The student already has an Active enrollment in this course.",
                exception);
        }
    }

    public async Task<bool> CancelAsync(DatabaseConnectionFactory connectionFactory, long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        return await CloseEnrollmentAsync(connectionFactory, courseEnrollmentId, "Cancelled", new[] { "Pending", "Active" }, cancellationToken: cancellationToken);
    }

    public async Task<bool> CompleteAsync(DatabaseConnectionFactory connectionFactory, long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        return await CloseEnrollmentAsync(connectionFactory, courseEnrollmentId, "Completed", new[] { "Active" }, cancellationToken: cancellationToken);
    }

    public async Task<CourseEnrollment?> GetActiveEnrollmentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long spaceMemberId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await CourseEnrollment.GetByCourseAndSpaceMemberAsync(
                connectionFactory,
                courseId,
                spaceMemberId,
                cancellationToken: cancellationToken))
            .FirstOrDefault(enrollment => enrollment.Status == "Active");
    }

    /// <summary>
    /// Returns one page of enrollments for a member, newest first.
    /// </summary>
    public async Task<PagedResult<CourseEnrollment>> GetPageBySpaceMemberIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        (int offset, int validatedPageSize) = InputValidator.ValidatePage(pageNumber, pageSize);
        (List<CourseEnrollment> items, int totalCount) = await CourseEnrollment.GetPageBySpaceMemberIdAsync(
            connectionFactory,
            spaceMemberId,
            offset,
            validatedPageSize,
            cancellationToken);

        return new PagedResult<CourseEnrollment>(items, pageNumber, validatedPageSize, totalCount);
    }

    private static async Task<bool> CloseEnrollmentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        string newStatus,
        string[] allowedCurrentStatuses,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CourseEnrollment? enrollment = await CourseEnrollment.GetByIdAsync(connectionFactory, courseEnrollmentId, cancellationToken: cancellationToken);
        if (enrollment is null)
        {
            return false;
        }

        if (!allowedCurrentStatuses.Contains(enrollment.Status))
        {
            throw new InvalidOperationException(
                $"An enrollment with status {enrollment.Status} cannot change to {newStatus}.");
        }

        enrollment.Status = newStatus;
        enrollment.EndedAt = DateTime.UtcNow;
        return await CourseEnrollment.UpdateAsync(connectionFactory, enrollment, cancellationToken: cancellationToken);
    }
}
