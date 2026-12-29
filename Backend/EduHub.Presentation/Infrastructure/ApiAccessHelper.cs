using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Shared server-side authorization checks for controllers.
/// Enforces PlatformAdmin, TeacherSpace Owner, Assistant permissions (role + Allow - Deny),
/// and Student ownership of their own enrollments/payments/attempts.
/// </summary>
public class ApiAccessHelper
{
    private readonly AuthorizationService _authorizationService;

    public ApiAccessHelper(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    public async Task EnsurePlatformAdminAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        CancellationToken cancellationToken)
    {
        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, personId, cancellationToken))
        {
            throw new UnauthorizedAccessException("PlatformAdmin access is required.");
        }
    }

    public async Task EnsureSpaceOwnerAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken)
    {
        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, personId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can perform this action.");
        }
    }

    public async Task EnsureSpaceOwnerOrAdminAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken)
    {
        if (await _authorizationService.IsPlatformAdminAsync(connectionFactory, personId, cancellationToken))
        {
            return;
        }

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, personId, cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner or PlatformAdmin can perform this action.");
        }
    }

    /// <summary>
    /// Allows PlatformAdmin, the TeacherSpace owner, or an active space member who holds
    /// the given TeacherSpace permission (after applying Allow/Deny overrides).
    /// </summary>
    public async Task EnsureSpacePermissionAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        if (await _authorizationService.IsPlatformAdminAsync(connectionFactory, personId, cancellationToken))
        {
            return;
        }

        if (await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, personId, cancellationToken))
        {
            return;
        }

        SpaceMember? member = await SpaceMember.GetActiveByTeacherSpaceAndPersonIdAsync(
            connectionFactory,
            teacherSpaceId,
            personId,
            cancellationToken);

        if (member is not null &&
            await _authorizationService.HasTeacherSpacePermissionAsync(
                connectionFactory,
                member.SpaceMemberId,
                permissionKey,
                cancellationToken))
        {
            return;
        }

        throw new UnauthorizedAccessException(
            $"Access denied. Required permission: {permissionKey}.");
    }

    public async Task EnsureCourseAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        Course course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken)
            ?? throw new KeyNotFoundException("Course not found.");

        await EnsureSpacePermissionAsync(connectionFactory, course.TeacherSpaceId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureSectionAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        CourseSection section = await CourseSection.GetByIdAsync(connectionFactory, courseSectionId, cancellationToken)
            ?? throw new KeyNotFoundException("Course section not found.");

        await EnsureCourseAccessAsync(connectionFactory, section.CourseId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureLessonAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long lessonId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        Lesson lesson = await Lesson.GetByIdAsync(connectionFactory, lessonId, cancellationToken)
            ?? throw new KeyNotFoundException("Lesson not found.");

        await EnsureSectionAccessAsync(connectionFactory, lesson.CourseSectionId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureVideoAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        Video video = await Video.GetByIdAsync(connectionFactory, videoId, cancellationToken)
            ?? throw new KeyNotFoundException("Video not found.");

        await EnsureLessonAccessAsync(connectionFactory, video.LessonId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureDiscountAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        Discount discount = await Discount.GetByIdAsync(connectionFactory, discountId, cancellationToken)
            ?? throw new KeyNotFoundException("Discount not found.");

        await EnsureSpacePermissionAsync(connectionFactory, discount.TeacherSpaceId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureSpaceMemberSelfOrPermissionAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        SpaceMember member = await SpaceMember.GetByIdAsync(connectionFactory, spaceMemberId, cancellationToken)
            ?? throw new KeyNotFoundException("Space member not found.");

        if (member.PersonId == personId &&
            member.Status == "Active" &&
            (member.AccessExpiresAt is null || member.AccessExpiresAt > DateTime.UtcNow))
        {
            return;
        }

        await EnsureSpacePermissionAsync(connectionFactory, member.TeacherSpaceId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureEnrollmentSelfOrPermissionAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        CourseEnrollment enrollment = await CourseEnrollment.GetByIdAsync(connectionFactory, courseEnrollmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment not found.");

        await EnsureSpaceMemberSelfOrPermissionAsync(
            connectionFactory,
            enrollment.SpaceMemberId,
            personId,
            permissionKey,
            cancellationToken);
    }

    public async Task EnsureEnrollmentOwnerSelfAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        long personId,
        CancellationToken cancellationToken)
    {
        CourseEnrollment enrollment = await CourseEnrollment.GetByIdAsync(connectionFactory, courseEnrollmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Enrollment not found.");

        SpaceMember member = await SpaceMember.GetByIdAsync(connectionFactory, enrollment.SpaceMemberId, cancellationToken)
            ?? throw new KeyNotFoundException("Space member not found.");

        if (member.PersonId != personId || member.Status != "Active" ||
            (member.AccessExpiresAt is not null && member.AccessExpiresAt <= DateTime.UtcNow))
        {
            throw new UnauthorizedAccessException("An active TeacherSpace membership is required to access these assessment attempts.");
        }
    }

    public async Task EnsurePaymentAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        long personId,
        string permissionKey,
        bool allowStudentSelf,
        CancellationToken cancellationToken)
    {
        CoursePayment payment = await CoursePayment.GetByIdAsync(connectionFactory, coursePaymentId, cancellationToken)
            ?? throw new KeyNotFoundException("Course payment not found.");

        if (allowStudentSelf && payment.StudentPersonIdSnapshot == personId)
        {
            return;
        }

        await EnsureSpacePermissionAsync(
            connectionFactory,
            payment.TeacherSpaceIdSnapshot,
            personId,
            permissionKey,
            cancellationToken);
    }

    public async Task EnsurePaymentReceiptAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long receiptId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        CoursePaymentReceipt receipt = await CoursePaymentReceipt.GetByIdAsync(connectionFactory, receiptId, cancellationToken)
            ?? throw new KeyNotFoundException("Receipt not found.");

        await EnsurePaymentAccessAsync(
            connectionFactory,
            receipt.CoursePaymentId,
            personId,
            permissionKey,
            allowStudentSelf: false,
            cancellationToken);
    }

    public async Task EnsureAssessmentAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        Assessment assessment = await Assessment.GetByIdAsync(connectionFactory, assessmentId, cancellationToken)
            ?? throw new KeyNotFoundException("Assessment not found.");

        await EnsureCourseAccessAsync(connectionFactory, assessment.CourseId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureQuestionAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        AssessmentQuestion question = await AssessmentQuestion.GetByIdAsync(connectionFactory, assessmentQuestionId, cancellationToken)
            ?? throw new KeyNotFoundException("Question not found.");

        await EnsureAssessmentAccessAsync(connectionFactory, question.AssessmentId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureOptionAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionOptionId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        AssessmentQuestionOption option = await AssessmentQuestionOption.GetByIdAsync(connectionFactory, assessmentQuestionOptionId, cancellationToken)
            ?? throw new KeyNotFoundException("Option not found.");

        await EnsureQuestionAccessAsync(connectionFactory, option.AssessmentQuestionId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureQuestionImageAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionImageId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        AssessmentQuestionImage image = await AssessmentQuestionImage.GetByIdAsync(connectionFactory, assessmentQuestionImageId, cancellationToken)
            ?? throw new KeyNotFoundException("Question image not found.");

        await EnsureQuestionAccessAsync(connectionFactory, image.AssessmentQuestionId, personId, permissionKey, cancellationToken);
    }

    public async Task EnsureAttemptSelfOrPermissionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken)
    {
        AssessmentAttempt attempt = await AssessmentAttempt.GetByIdAsync(connectionFactory, assessmentAttemptId, cancellationToken)
            ?? throw new KeyNotFoundException("Attempt not found.");

        await EnsureEnrollmentSelfOrPermissionAsync(
            connectionFactory,
            attempt.CourseEnrollmentId,
            personId,
            permissionKey,
            cancellationToken);
    }

    public async Task EnsureAttemptStudentSelfAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        long personId,
        CancellationToken cancellationToken)
    {
        AssessmentAttempt attempt = await AssessmentAttempt.GetByIdAsync(connectionFactory, assessmentAttemptId, cancellationToken)
            ?? throw new KeyNotFoundException("Attempt not found.");

        await EnsureEnrollmentOwnerSelfAsync(connectionFactory, attempt.CourseEnrollmentId, personId, cancellationToken);
    }

    public async Task EnsureStudentAnswerGradeAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentAnswerId,
        long personId,
        CancellationToken cancellationToken)
    {
        StudentAnswer answer = await StudentAnswer.GetByIdAsync(connectionFactory, studentAnswerId, cancellationToken)
            ?? throw new KeyNotFoundException("Answer not found.");

        AssessmentAttempt attempt = await AssessmentAttempt.GetByIdAsync(connectionFactory, answer.AssessmentAttemptId, cancellationToken)
            ?? throw new KeyNotFoundException("Attempt not found.");

        await EnsureAssessmentAccessAsync(
            connectionFactory,
            attempt.AssessmentId,
            personId,
            SpacePermissions.AssessmentsGrade,
            cancellationToken);
    }
}
