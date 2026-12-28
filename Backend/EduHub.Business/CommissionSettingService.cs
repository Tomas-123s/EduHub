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
    public async Task<CourseCommissionSetting?> GetCurrentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await CourseCommissionSetting.GetCurrentByCourseIdAsync(
            connectionFactory,
            courseId,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Closes the current setting and saves a new one. Existing snapshots are never changed.
    /// </summary>
    public async Task<long> ConfigureAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string commissionType,
        decimal commissionValue,
        long configuredByPersonId,
        DateTime effectiveFrom,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, configuredByPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can configure course commissions.");
        }

        string cleanCommissionType = ValidateCommission(commissionType, commissionValue);

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (course is null)
        {
            throw new InvalidOperationException("The course does not exist.");
        }

        if (await Person.GetByIdAsync(connectionFactory, configuredByPersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The configuring person does not exist.");
        }

        DateTime start = effectiveFrom.ToUniversalTime();

        try
        {
            await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
            CourseCommissionSetting? current = await CourseCommissionSetting.GetCurrentByCourseIdAsync(
                transaction,
                courseId,
                cancellationToken: cancellationToken);
            if (current is not null)
            {
                if (start <= current.EffectiveFrom)
                {
                    throw new ArgumentException(
                        "The new setting must start after the current setting's EffectiveFrom.",
                        nameof(effectiveFrom));
                }

                current.EffectiveTo = start;
                await CourseCommissionSetting.UpdateAsync(transaction, current, cancellationToken: cancellationToken);
            }

            long settingId = await CourseCommissionSetting.InsertAsync(
                transaction,
                new CourseCommissionSetting
                {
                    CourseId = courseId,
                    CourseIdSnapshot = course.CourseId,
                    CourseTitleSnapshot = course.Title,
                    TeacherSpaceIdSnapshot = course.TeacherSpaceId,
                    CommissionType = cleanCommissionType,
                    CommissionValue = commissionValue,
                    EffectiveFrom = start,
                    EffectiveTo = null,
                    ConfiguredByPersonId = configuredByPersonId
                }, cancellationToken: cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return settingId;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "The course commission setting changed at the same time. Reload and try again.",
                exception);
        }
    }

    /// <summary>
    /// Calculates the commission per student from a course's original price.
    /// </summary>
    public decimal CalculatePerStudentCommission(
        string commissionType,
        decimal commissionValue,
        decimal originalCoursePrice)
    {
        string cleanCommissionType = ValidateCommission(commissionType, commissionValue);

        if (originalCoursePrice < 0)
        {
            throw new ArgumentException("Original course price cannot be negative.", nameof(originalCoursePrice));
        }

        if (cleanCommissionType == "Percentage")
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
    public async Task<long> RecordFirstEnrollmentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        long result = await RecordFirstEnrollmentAsync(transaction, courseEnrollmentId, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return result;
    }

    /// <summary>
    /// Records the lifetime commission snapshot inside an existing transaction.
    /// </summary>
    public async Task<long> RecordFirstEnrollmentAsync(
        DatabaseTransaction transaction,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        CourseEnrollment? enrollment = await CourseEnrollment.GetByIdAsync(transaction, courseEnrollmentId, cancellationToken: cancellationToken);
        if (enrollment is null)
        {
            throw new InvalidOperationException("The course enrollment does not exist.");
        }

        // Offline students have no platform commission fee.
        if (enrollment.Mode == "Offline")
        {
            return 0;
        }

        Course? course = await Course.GetByIdAsync(transaction, enrollment.CourseId, cancellationToken: cancellationToken);
        if (course is null)
        {
            throw new InvalidOperationException("The enrolled course does not exist.");
        }

        SpaceMember? member = await SpaceMember.GetByIdAsync(transaction, enrollment.SpaceMemberId, cancellationToken: cancellationToken);
        if (member is null)
        {
            throw new InvalidOperationException("The enrollment membership does not exist.");
        }

        CourseCommissionStudent? existing = await CourseCommissionStudent.GetByCourseAndStudentAsync(
            transaction,
            course.CourseId,
            member.PersonId,
            cancellationToken: cancellationToken);
        if (existing is not null)
        {
            return existing.CourseCommissionStudentId;
        }

        long? settingId = null;
        string commissionType;
        decimal commissionValue;

        CourseCommissionSetting? setting = await CourseCommissionSetting.GetCurrentByCourseIdAsync(
            transaction,
            course.CourseId,
            cancellationToken: cancellationToken);

        if (setting is not null)
        {
            settingId = setting.CourseCommissionSettingId;
            commissionType = setting.CommissionType;
            commissionValue = setting.CommissionValue;
        }
        else
        {
            // Automatic fallback: calculate online student fee directly from the teacher's active plan.
            TeacherSubscription? activeSub = await TeacherSubscription.GetActiveByTeacherSpaceIdAsync(
                transaction,
                course.TeacherSpaceId,
                cancellationToken: cancellationToken);
            if (activeSub is null)
            {
                throw new InvalidOperationException(
                    "لا يوجد اشتراك باقة نشط للمعلم أو إعداد عمولة يدوي لهذا الكورس لحساب رسوم الطالب الأونلاين.");
            }

            TeacherPlan? plan = await TeacherPlan.GetByIdAsync(
                transaction,
                activeSub.TeacherPlanId,
                cancellationToken: cancellationToken);
            if (plan is null)
            {
                throw new InvalidOperationException("الباقة المرتبطة باشتراك المعلم غير موجودة.");
            }

            commissionType = plan.OnlineStudentFeeType == "Percentage" ? "Percentage" : "FixedPerStudent";
            commissionValue = plan.OnlineStudentFee;
        }

        Person? student = await Person.GetByIdAsync(transaction, member.PersonId, cancellationToken: cancellationToken);
        if (student is null ||
            await StudentProfile.GetByIdAsync(transaction, member.PersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The enrolled person is not a valid student.");
        }

        decimal commissionAmount = CalculatePerStudentCommission(
            commissionType,
            commissionValue,
            course.OriginalPrice);

        try
        {
            return await CourseCommissionStudent.InsertAsync(
                transaction,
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
                    CourseCommissionSettingId = settingId,
                    CommissionTypeSnapshot = commissionType,
                    CommissionValueSnapshot = commissionValue,
                    OriginalCoursePriceSnapshot = course.OriginalPrice,
                    CommissionAmountSnapshot = commissionAmount,
                    MonthlyCourseDueId = null
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            CourseCommissionStudent? raced = await CourseCommissionStudent.GetByCourseAndStudentAsync(
                transaction,
                course.CourseId,
                member.PersonId,
                cancellationToken: cancellationToken);
            if (raced is not null)
            {
                return raced.CourseCommissionStudentId;
            }

            throw new InvalidOperationException("The first enrollment commission snapshot already exists.", exception);
        }
    }

    private static string ValidateCommission(string commissionType, decimal commissionValue)
    {
        string cleanCommissionType = InputValidator.RequireChoice(
            commissionType,
            CommissionTypes,
            nameof(commissionType));

        InputValidator.RequireNonNegative(commissionValue, nameof(commissionValue));

        if (cleanCommissionType == "Percentage" && commissionValue > 100)
        {
            throw new ArgumentException("Percentage commission cannot exceed 100.", nameof(commissionValue));
        }

        return cleanCommissionType;
    }
}
