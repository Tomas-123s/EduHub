using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Configures per-course commission settings and records each student's once-per-course
/// commission snapshot on their first enrollment.
/// </summary>
public class CommissionSettingService
{
    private static readonly string[] CommissionTypes = { "Percentage", "FixedPerStudent" };

    private readonly AuthorizationService _authorizationService;

    public CommissionSettingService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Returns the current commission setting for a course, or null when none exists.
    /// </summary>
    public CourseCommissionSetting? GetCurrent(
        DatabaseConnectionFactory connectionFactory,
        long courseId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return CourseCommissionSetting.GetAll(connectionFactory)
            .FirstOrDefault(setting => setting.CourseId == courseId && setting.EffectiveTo is null);
    }

    /// <summary>
    /// Closes the current setting and saves a new one. Existing snapshots are never changed.
    /// </summary>
    public long Configure(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string commissionType,
        decimal commissionValue,
        long configuredByPersonId,
        DateTime effectiveFrom)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!_authorizationService.IsPlatformAdmin(connectionFactory, configuredByPersonId))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can configure course commissions.");
        }

        ValidateCommission(commissionType, commissionValue);

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null)
        {
            throw new InvalidOperationException("The course does not exist.");
        }

        if (Person.GetById(connectionFactory, configuredByPersonId) is null)
        {
            throw new InvalidOperationException("The configuring person does not exist.");
        }

        DateTime start = effectiveFrom.ToUniversalTime();
        CourseCommissionSetting? current = GetCurrent(connectionFactory, courseId);
        if (current is not null)
        {
            if (start <= current.EffectiveFrom)
            {
                throw new ArgumentException(
                    "The new setting must start after the current setting's EffectiveFrom.",
                    nameof(effectiveFrom));
            }

            current.EffectiveTo = start;
            CourseCommissionSetting.Update(connectionFactory, current);
        }

        return CourseCommissionSetting.Insert(
            connectionFactory,
            new CourseCommissionSetting
            {
                CourseId = courseId,
                CourseIdSnapshot = course.CourseId,
                CourseTitleSnapshot = course.Title,
                TeacherSpaceIdSnapshot = course.TeacherSpaceId,
                CommissionType = commissionType,
                CommissionValue = commissionValue,
                EffectiveFrom = start,
                EffectiveTo = null,
                ConfiguredByPersonId = configuredByPersonId
            });
    }

    /// <summary>
    /// Calculates the commission per student from a course's original price.
    /// </summary>
    public decimal CalculatePerStudentCommission(
        string commissionType,
        decimal commissionValue,
        decimal originalCoursePrice)
    {
        ValidateCommission(commissionType, commissionValue);

        if (originalCoursePrice < 0)
        {
            throw new ArgumentException("Original course price cannot be negative.", nameof(originalCoursePrice));
        }

        if (commissionType == "Percentage")
        {
            return decimal.Round(
                originalCoursePrice * commissionValue / 100m,
                2,
                MidpointRounding.AwayFromZero);
        }

        return commissionValue;
    }

    /// <summary>
    /// Records the lifetime commission snapshot for a student's first enrollment in a course.
    /// Returns the existing snapshot id without creating another row when already counted.
    /// </summary>
    public long RecordFirstEnrollment(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        CourseEnrollment? enrollment = CourseEnrollment.GetById(connectionFactory, courseEnrollmentId);
        if (enrollment is null)
        {
            throw new InvalidOperationException("The course enrollment does not exist.");
        }

        Course? course = Course.GetById(connectionFactory, enrollment.CourseId);
        if (course is null)
        {
            throw new InvalidOperationException("The enrolled course does not exist.");
        }

        SpaceMember? member = SpaceMember.GetById(connectionFactory, enrollment.SpaceMemberId);
        if (member is null)
        {
            throw new InvalidOperationException("The enrollment membership does not exist.");
        }

        CourseCommissionStudent? existing = CourseCommissionStudent.GetAll(connectionFactory)
            .FirstOrDefault(item =>
                item.CourseIdSnapshot == course.CourseId &&
                item.StudentPersonId == member.PersonId);
        if (existing is not null)
        {
            return existing.CourseCommissionStudentId;
        }

        CourseCommissionSetting? setting = GetCurrent(connectionFactory, course.CourseId);
        if (setting is null)
        {
            throw new InvalidOperationException("The course has no current commission setting.");
        }

        Person? student = Person.GetById(connectionFactory, member.PersonId);
        if (student is null || StudentProfile.GetById(connectionFactory, member.PersonId) is null)
        {
            throw new InvalidOperationException("The enrolled person is not a valid student.");
        }

        decimal commissionAmount = CalculatePerStudentCommission(
            setting.CommissionType,
            setting.CommissionValue,
            course.OriginalPrice);

        return CourseCommissionStudent.Insert(
            connectionFactory,
            new CourseCommissionStudent
            {
                CourseId = course.CourseId,
                CourseIdSnapshot = course.CourseId,
                CourseTitleSnapshot = course.Title,
                StudentPersonId = student.PersonId,
                StudentNameSnapshot = student.FullName,
                StudentPhoneSnapshot = student.Phone,
                FirstCourseEnrollmentId = enrollment.CourseEnrollmentId,
                FirstCourseEnrollmentIdSnapshot = enrollment.CourseEnrollmentId,
                FirstEnrolledAt = enrollment.EnrolledAt,
                CourseCommissionSettingId = setting.CourseCommissionSettingId,
                CommissionTypeSnapshot = setting.CommissionType,
                CommissionValueSnapshot = setting.CommissionValue,
                OriginalCoursePriceSnapshot = course.OriginalPrice,
                CommissionAmountSnapshot = commissionAmount,
                MonthlyCourseDueId = null
            });
    }

    private static void ValidateCommission(string commissionType, decimal commissionValue)
    {
        if (!CommissionTypes.Contains(commissionType))
        {
            throw new ArgumentException(
                "Commission type must be Percentage or FixedPerStudent.",
                nameof(commissionType));
        }

        if (commissionValue < 0)
        {
            throw new ArgumentException("Commission value cannot be negative.", nameof(commissionValue));
        }

        if (commissionType == "Percentage" && commissionValue > 100)
        {
            throw new ArgumentException("Percentage commission cannot exceed 100.", nameof(commissionValue));
        }
    }
}
