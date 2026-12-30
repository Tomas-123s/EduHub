using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages assessments (exams and assignments) attached to courses.
/// Maximum attempts is fixed at one by the current schema and decisions.
/// </summary>
public class AssessmentService
{
    private static readonly string[] AllowedTypes = { "Exam", "Assignment" };

    private readonly AuthorizationService _authorizationService;

    public AssessmentService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string title,
        string? description,
        string assessmentType,
        short? timeLimitMinutes = null,
        bool randomizeQuestions = false,
        bool randomizeOptions = false,
        DateTime? availableAt = null,
        DateTime? closedAt = null,
        long? courseSectionId = null,
        long? lessonId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        (long? resolvedSectionId, long? resolvedLessonId) = await ResolveAndValidatePlacementAsync(
            connectionFactory,
            courseId,
            courseSectionId,
            lessonId,
            cancellationToken);

        Assessment assessment = new Assessment
        {
            CourseId = courseId,
            CourseSectionId = resolvedSectionId,
            LessonId = resolvedLessonId,
            Title = ValidateTitle(title),
            Description = NormalizeOptional(description),
            AssessmentType = ValidateType(assessmentType),
            IsPublished = false,
            MaximumAttempts = 1,
            TimeLimitMinutes = ValidateTimeLimit(timeLimitMinutes),
            RandomizeQuestions = randomizeQuestions,
            RandomizeOptions = randomizeOptions,
            AvailableAt = availableAt?.ToUniversalTime(),
            ClosedAt = closedAt?.ToUniversalTime()
        };

        ValidateDates(assessment.AvailableAt, assessment.ClosedAt);
        return await Assessment.InsertAsync(connectionFactory, assessment, cancellationToken: cancellationToken);
    }

    public async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        string title,
        string? description,
        string assessmentType,
        short? timeLimitMinutes,
        bool randomizeQuestions,
        bool randomizeOptions,
        DateTime? availableAt,
        DateTime? closedAt,
        long? courseSectionId = null,
        long? lessonId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, assessmentId, cancellationToken: cancellationToken);
        if (assessment is null)
        {
            return false;
        }

        string cleanTitle = ValidateTitle(title);
        string cleanType = ValidateType(assessmentType);
        short? cleanLimit = ValidateTimeLimit(timeLimitMinutes);
        DateTime? openAt = availableAt?.ToUniversalTime();
        DateTime? closeAt = closedAt?.ToUniversalTime();
        ValidateDates(openAt, closeAt);

        if (assessment.CorrectAnswersRevealedAt is not null)
        {
            throw new InvalidOperationException("An assessment with revealed answers cannot be edited.");
        }

        (long? resolvedSectionId, long? resolvedLessonId) = await ResolveAndValidatePlacementAsync(
            connectionFactory,
            assessment.CourseId,
            courseSectionId,
            lessonId,
            cancellationToken);

        assessment.CourseSectionId = resolvedSectionId;
        assessment.LessonId = resolvedLessonId;
        assessment.Title = cleanTitle;
        assessment.Description = NormalizeOptional(description);
        assessment.AssessmentType = cleanType;
        assessment.TimeLimitMinutes = cleanLimit;
        assessment.RandomizeQuestions = randomizeQuestions;
        assessment.RandomizeOptions = randomizeOptions;
        assessment.AvailableAt = openAt;
        assessment.ClosedAt = closeAt;
        return await Assessment.UpdateAsync(connectionFactory, assessment, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Publishes or unpublishes an assessment. Publishing requires at least one question
    /// and exactly one correct option for every MultipleChoice question.
    /// </summary>
    public async Task<bool> SetPublishedAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        bool isPublished,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, assessmentId, cancellationToken: cancellationToken);
        if (assessment is null)
        {
            return false;
        }

        if (isPublished)
        {
            List<AssessmentQuestion> questions = (await AssessmentQuestion.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
                .Where(question => question.AssessmentId == assessmentId)
                .ToList();

            if (questions.Count == 0)
            {
                throw new InvalidOperationException("An assessment must have at least one question before publishing.");
            }

            foreach (AssessmentQuestion question in questions.Where(q => q.QuestionType == "MultipleChoice"))
            {
                int correctCount = (await AssessmentQuestionOption.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
                    .Count(option => option.AssessmentQuestionId == question.AssessmentQuestionId && option.IsCorrect);
                if (correctCount != 1)
                {
                    throw new InvalidOperationException(
                        "Every MultipleChoice question must have exactly one correct option before publishing.");
                }
            }
        }

        assessment.IsPublished = isPublished;
        return await Assessment.UpdateAsync(connectionFactory, assessment, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Reveals correct answers after the assessment is closed and all submitted attempts are graded.
    /// </summary>
    public async Task<bool> RevealCorrectAnswersAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long actorPersonId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, assessmentId, cancellationToken: cancellationToken);
        if (assessment is null)
        {
            return false;
        }

        Course? course = await Course.GetByIdAsync(connectionFactory, assessment.CourseId, cancellationToken: cancellationToken);
        if (course is null ||
            !await _authorizationService.IsSpaceOwnerAsync(connectionFactory, course.TeacherSpaceId, actorPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can reveal correct answers.");
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (assessment.ClosedAt is null || now < assessment.ClosedAt)
        {
            throw new InvalidOperationException("Correct answers can only be revealed after the assessment is closed.");
        }

        bool gradingPending = (await AssessmentAttempt.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).Any(attempt =>
            attempt.AssessmentId == assessmentId &&
            attempt.Status == "Submitted" &&
            attempt.GradingStatus != "Complete");
        if (gradingPending)
        {
            throw new InvalidOperationException("Correct answers can only be revealed after all grading is complete.");
        }

        if (assessment.CorrectAnswersRevealedAt is null)
        {
            assessment.CorrectAnswersRevealedAt = now;
            assessment.CorrectAnswersRevealedByPersonId = actorPersonId;
            return await Assessment.UpdateAsync(connectionFactory, assessment, cancellationToken: cancellationToken);
        }

        return true;
    }

    public async Task<Assessment?> GetByIdAsync(DatabaseConnectionFactory connectionFactory, long assessmentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Assessment.GetByIdAsync(connectionFactory, assessmentId, cancellationToken: cancellationToken);
    }

    public async Task<List<Assessment>> GetByCourseAsync(DatabaseConnectionFactory connectionFactory, long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await Assessment.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(assessment => assessment.CourseId == courseId)
            .OrderBy(assessment => assessment.CreatedAt)
            .ToList();
    }

    /// <summary>
    /// Returns one page of assessments in a course.
    /// </summary>
    public async Task<PagedResult<Assessment>> GetPageByCourseAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        (int offset, int validatedPageSize) = InputValidator.ValidatePage(pageNumber, pageSize);
        (List<Assessment> items, int totalCount) = await Assessment.GetPageByCourseIdAsync(
            connectionFactory,
            courseId,
            offset,
            validatedPageSize,
            cancellationToken);

        return new PagedResult<Assessment>(items, pageNumber, validatedPageSize, totalCount);
    }

    private static string ValidateTitle(string? title)
    {
        string clean = title?.Trim() ?? string.Empty;
        if (clean.Length == 0 || clean.Length > 200)
        {
            throw new ArgumentException("Assessment title is required and must be 200 characters or fewer.", nameof(title));
        }

        return clean;
    }

    private static string ValidateType(string type)
    {
        if (!AllowedTypes.Contains(type))
        {
            throw new ArgumentException("Assessment type must be Exam or Assignment.", nameof(type));
        }

        return type;
    }

    private static short? ValidateTimeLimit(short? timeLimitMinutes)
    {
        if (timeLimitMinutes is not null && timeLimitMinutes <= 0)
        {
            throw new ArgumentOutOfRangeException(nameof(timeLimitMinutes), "Time limit must be greater than zero when set.");
        }

        return timeLimitMinutes;
    }

    private static void ValidateDates(DateTime? availableAt, DateTime? closedAt)
    {
        if (availableAt is not null && closedAt is not null && availableAt >= closedAt)
        {
            throw new ArgumentException("Available time must be before closing time.");
        }
    }

    private static string? NormalizeOptional(string? value)
    {
        return string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }

    private static async Task<(long? SectionId, long? LessonId)> ResolveAndValidatePlacementAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long? courseSectionId,
        long? lessonId,
        CancellationToken cancellationToken)
    {
        if (lessonId is not null)
        {
            Lesson? lesson = await Lesson.GetByIdAsync(connectionFactory, lessonId.Value, cancellationToken: cancellationToken);
            if (lesson is null)
            {
                throw new InvalidOperationException("The selected lesson does not exist.");
            }

            CourseSection? parentSection = await CourseSection.GetByIdAsync(
                connectionFactory,
                lesson.CourseSectionId,
                cancellationToken: cancellationToken);
            if (parentSection is null || parentSection.CourseId != courseId)
            {
                throw new InvalidOperationException("The selected lesson does not belong to this course.");
            }

            if (courseSectionId is not null && courseSectionId.Value != lesson.CourseSectionId)
            {
                throw new InvalidOperationException("The selected lesson does not belong to the selected section.");
            }

            return (lesson.CourseSectionId, lesson.LessonId);
        }

        if (courseSectionId is not null)
        {
            CourseSection? section = await CourseSection.GetByIdAsync(
                connectionFactory,
                courseSectionId.Value,
                cancellationToken: cancellationToken);
            if (section is null || section.CourseId != courseId)
            {
                throw new InvalidOperationException("The selected section does not belong to this course.");
            }

            return (section.CourseSectionId, null);
        }

        return (null, null);
    }
}
