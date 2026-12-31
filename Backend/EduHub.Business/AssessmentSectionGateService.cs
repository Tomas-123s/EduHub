using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

public sealed record CourseSectionAccess(
    long CourseSectionId,
    bool IsLocked,
    long? RequiredAssessmentId,
    string? RequiredAssessmentTitle,
    decimal? RequiredScorePercentage,
    decimal? CurrentBestScorePercentage);

/// <summary>
/// Configures section unlock rules and checks student access against graded exam results.
/// </summary>
public class AssessmentSectionGateService
{
    public async Task<AssessmentSectionGate?> GetByAssessmentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        return await AssessmentSectionGate.GetByAssessmentIdAsync(connectionFactory, assessmentId, cancellationToken);
    }

    public async Task SetGateAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long targetCourseSectionId,
        decimal requiredScorePercentage,
        CancellationToken cancellationToken = default)
    {
        if (requiredScorePercentage is < 0 or > 100)
        {
            throw new ArgumentOutOfRangeException(nameof(requiredScorePercentage), "The required score must be from 0 to 100 percent.");
        }

        Assessment assessment = await Assessment.GetByIdAsync(
            connectionFactory, assessmentId, cancellationToken: cancellationToken)
            ?? throw new KeyNotFoundException("Assessment not found.");
        if (assessment.AssessmentType != "Exam")
        {
            throw new InvalidOperationException("Only an exam can unlock a course section.");
        }

        CourseSection targetSection = await CourseSection.GetByIdAsync(
            connectionFactory, targetCourseSectionId, cancellationToken)
            ?? throw new KeyNotFoundException("Target course section not found.");
        if (assessment.CourseId != targetSection.CourseId)
        {
            throw new InvalidOperationException("The exam and the locked section must belong to the same course.");
        }

        CourseSection? examSection = await GetAssessmentSectionAsync(connectionFactory, assessment, cancellationToken);
        if (examSection is not null && examSection.SortOrder >= targetSection.SortOrder)
        {
            throw new InvalidOperationException("The exam must be in a section before the section it unlocks.");
        }

        AssessmentSectionGate? otherGate = await AssessmentSectionGate.GetByCourseSectionIdAsync(
            connectionFactory, targetCourseSectionId, cancellationToken);
        if (otherGate is not null && otherGate.AssessmentId != assessmentId)
        {
            throw new InvalidOperationException("This section is already locked by another exam. Remove its current rule first.");
        }

        await AssessmentSectionGate.SaveAsync(
            connectionFactory, assessmentId, targetCourseSectionId, requiredScorePercentage, cancellationToken);
    }

    public Task<bool> RemoveGateAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        return AssessmentSectionGate.DeleteAsync(connectionFactory, assessmentId, cancellationToken);
    }

    public async Task<List<CourseSectionAccess>> GetCourseAccessAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        Course course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken)
            ?? throw new KeyNotFoundException("Course not found.");
        CourseEnrollment enrollment = await GetActiveEnrollmentAsync(
            connectionFactory, course, studentPersonId, cancellationToken);

        List<CourseSection> sections = await CourseSection.GetByCourseIdAsync(
            connectionFactory, courseId, cancellationToken: cancellationToken);
        List<AssessmentSectionGate> gates = await AssessmentSectionGate.GetByCourseIdAsync(
            connectionFactory, courseId, cancellationToken);
        List<AssessmentAttempt> attempts = await AssessmentAttempt.GetByEnrollmentIdAsync(
            connectionFactory, enrollment.CourseEnrollmentId, cancellationToken);

        List<CourseSectionAccess> result = new List<CourseSectionAccess>(sections.Count);
        foreach (CourseSection section in sections)
        {
            AssessmentSectionGate? gate = gates.FirstOrDefault(item => item.CourseSectionId == section.CourseSectionId);
            if (gate is null)
            {
                result.Add(new CourseSectionAccess(section.CourseSectionId, false, null, null, null, null));
                continue;
            }

            List<decimal> completeScores = attempts
                .Where(attempt => attempt.AssessmentId == gate.AssessmentId &&
                                  attempt.GradingStatus == "Complete" &&
                                  attempt.TotalMarks is > 0)
                .Select(attempt => (attempt.EarnedMarks ?? 0m) * 100m / attempt.TotalMarks!.Value)
                .ToList();
            decimal? bestScore = completeScores.Count == 0 ? null : completeScores.Max();
            bool unlocked = bestScore >= gate.RequiredScorePercentage;
            result.Add(new CourseSectionAccess(
                section.CourseSectionId,
                !unlocked,
                gate.AssessmentId,
                gate.AssessmentTitle,
                gate.RequiredScorePercentage,
                bestScore));
        }

        return result;
    }

    public async Task EnsureStudentCanAccessSectionAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        CourseSection section = await CourseSection.GetByIdAsync(
            connectionFactory, courseSectionId, cancellationToken)
            ?? throw new KeyNotFoundException("Course section not found.");
        List<CourseSectionAccess> access = await GetCourseAccessAsync(
            connectionFactory, section.CourseId, studentPersonId, cancellationToken);
        CourseSectionAccess sectionAccess = access.First(item => item.CourseSectionId == courseSectionId);
        if (sectionAccess.IsLocked)
        {
            string requirement = sectionAccess.RequiredScorePercentage?.ToString("0.##") ?? "0";
            throw new UnauthorizedAccessException(
                $"This section is locked. Pass '{sectionAccess.RequiredAssessmentTitle}' with at least {requirement}% to unlock it.");
        }
    }

    public async Task EnsureStudentCanAccessAssessmentAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        Assessment assessment = await Assessment.GetByIdAsync(
            connectionFactory, assessmentId, cancellationToken: cancellationToken)
            ?? throw new KeyNotFoundException("Assessment not found.");
        CourseSection? section = await GetAssessmentSectionAsync(connectionFactory, assessment, cancellationToken);
        if (section is not null)
        {
            await EnsureStudentCanAccessSectionAsync(
                connectionFactory, section.CourseSectionId, studentPersonId, cancellationToken);
        }
    }

    public async Task<bool> IsGateAssessmentAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        return await AssessmentSectionGate.GetByAssessmentIdAsync(
            connectionFactory, assessmentId, cancellationToken) is not null;
    }

    private static async Task<CourseSection?> GetAssessmentSectionAsync(
        DatabaseConnectionFactory connectionFactory,
        Assessment assessment,
        CancellationToken cancellationToken)
    {
        if (assessment.LessonId is not null)
        {
            Lesson lesson = await Lesson.GetByIdAsync(
                connectionFactory, assessment.LessonId.Value, cancellationToken: cancellationToken)
                ?? throw new InvalidOperationException("The exam lesson was not found.");
            return await CourseSection.GetByIdAsync(connectionFactory, lesson.CourseSectionId, cancellationToken);
        }

        return assessment.CourseSectionId is null
            ? null
            : await CourseSection.GetByIdAsync(connectionFactory, assessment.CourseSectionId.Value, cancellationToken);
    }

    private static async Task<CourseEnrollment> GetActiveEnrollmentAsync(
        DatabaseConnectionFactory connectionFactory,
        Course course,
        long studentPersonId,
        CancellationToken cancellationToken)
    {
        SpaceMember? member = await SpaceMember.GetActiveByTeacherSpaceAndPersonIdAsync(
            connectionFactory, course.TeacherSpaceId, studentPersonId, cancellationToken);
        if (member is null || (member.AccessExpiresAt is not null && member.AccessExpiresAt <= DateTime.UtcNow))
        {
            throw new UnauthorizedAccessException("An active membership in this TeacherSpace is required.");
        }

        return (await CourseEnrollment.GetAllAsync(connectionFactory, cancellationToken))
            .FirstOrDefault(enrollment => enrollment.CourseId == course.CourseId &&
                                          enrollment.SpaceMemberId == member.SpaceMemberId &&
                                          enrollment.Status == "Active" &&
                                          enrollment.EndedAt is null)
            ?? throw new UnauthorizedAccessException("An active course enrollment is required.");
    }
}
