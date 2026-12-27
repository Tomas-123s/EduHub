using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages student course enrollments and their status transitions.
/// A new enrollment row is created when a student re-enrolls.
/// </summary>
public class EnrollmentService
{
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
    public long Enroll(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long spaceMemberId,
        string mode)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (mode != "Online" && mode != "Offline")
        {
            throw new ArgumentException("Enrollment mode must be Online or Offline.", nameof(mode));
        }

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        if (!course.IsPublished)
        {
            throw new InvalidOperationException("Students can only enroll in a published course.");
        }

        SpaceMember? member = SpaceMember.GetById(connectionFactory, spaceMemberId);
        if (member is null || member.Status != "Active" || member.TeacherSpaceId != course.TeacherSpaceId)
        {
            throw new InvalidOperationException(
                "Enrollment requires an Active membership in the course's TeacherSpace.");
        }

        if (StudentProfile.GetById(connectionFactory, member.PersonId) is null)
        {
            throw new InvalidOperationException("Only a student member can enroll in a course.");
        }

        bool duplicateOpenEnrollment = CourseEnrollment.GetAll(connectionFactory).Any(enrollment =>
            enrollment.CourseId == courseId &&
            enrollment.SpaceMemberId == spaceMemberId &&
            (enrollment.Status == "Pending" || enrollment.Status == "Active"));
        if (duplicateOpenEnrollment)
        {
            throw new InvalidOperationException("The student already has a Pending or Active enrollment in this course.");
        }

        if (_commissionSettingService.GetCurrent(connectionFactory, courseId) is null)
        {
            throw new InvalidOperationException("The course has no current commission setting.");
        }

        long enrollmentId = CourseEnrollment.Insert(
            connectionFactory,
            new CourseEnrollment
            {
                CourseId = courseId,
                SpaceMemberId = spaceMemberId,
                Mode = mode,
                Status = "Pending"
            });

        _commissionSettingService.RecordFirstEnrollment(connectionFactory, enrollmentId);
        return enrollmentId;
    }

    /// <summary>
    /// Activates a Pending enrollment after its payment is confirmed.
    /// </summary>
    public bool ActivateAfterConfirmedPayment(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CourseEnrollment? enrollment = CourseEnrollment.GetById(connectionFactory, courseEnrollmentId);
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
        return CourseEnrollment.Update(connectionFactory, enrollment);
    }

    public bool Cancel(DatabaseConnectionFactory connectionFactory, long courseEnrollmentId)
    {
        return CloseEnrollment(connectionFactory, courseEnrollmentId, "Cancelled", new[] { "Pending", "Active" });
    }

    public bool Complete(DatabaseConnectionFactory connectionFactory, long courseEnrollmentId)
    {
        return CloseEnrollment(connectionFactory, courseEnrollmentId, "Completed", new[] { "Active" });
    }

    public CourseEnrollment? GetActiveEnrollment(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long spaceMemberId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return CourseEnrollment.GetAll(connectionFactory)
            .FirstOrDefault(enrollment =>
                enrollment.CourseId == courseId &&
                enrollment.SpaceMemberId == spaceMemberId &&
                enrollment.Status == "Active");
    }

    private static bool CloseEnrollment(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        string newStatus,
        string[] allowedCurrentStatuses)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CourseEnrollment? enrollment = CourseEnrollment.GetById(connectionFactory, courseEnrollmentId);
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
        return CourseEnrollment.Update(connectionFactory, enrollment);
    }
}
