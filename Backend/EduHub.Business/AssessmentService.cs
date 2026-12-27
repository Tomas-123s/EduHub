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

    public long Create(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string title,
        string? description,
        string assessmentType,
        short? timeLimitMinutes = null,
        bool randomizeQuestions = false,
        bool randomizeOptions = false,
        DateTime? availableAt = null,
        DateTime? closedAt = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        Assessment assessment = new Assessment
        {
            CourseId = courseId,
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
        return Assessment.Insert(connectionFactory, assessment);
    }

    public bool Update(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        string title,
        string? description,
        string assessmentType,
        short? timeLimitMinutes,
        bool randomizeQuestions,
        bool randomizeOptions,
        DateTime? availableAt,
        DateTime? closedAt)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Assessment? assessment = Assessment.GetById(connectionFactory, assessmentId);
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

        assessment.Title = cleanTitle;
        assessment.Description = NormalizeOptional(description);
        assessment.AssessmentType = cleanType;
        assessment.TimeLimitMinutes = cleanLimit;
        assessment.RandomizeQuestions = randomizeQuestions;
        assessment.RandomizeOptions = randomizeOptions;
        assessment.AvailableAt = openAt;
        assessment.ClosedAt = closeAt;
        return Assessment.Update(connectionFactory, assessment);
    }

    /// <summary>
    /// Publishes or unpublishes an assessment. Publishing requires at least one question
    /// and exactly one correct option for every MultipleChoice question.
    /// </summary>
    public bool SetPublished(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        bool isPublished)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Assessment? assessment = Assessment.GetById(connectionFactory, assessmentId);
        if (assessment is null)
        {
            return false;
        }

        if (isPublished)
        {
            List<AssessmentQuestion> questions = AssessmentQuestion.GetAll(connectionFactory)
                .Where(question => question.AssessmentId == assessmentId)
                .ToList();

            if (questions.Count == 0)
            {
                throw new InvalidOperationException("An assessment must have at least one question before publishing.");
            }

            foreach (AssessmentQuestion question in questions.Where(q => q.QuestionType == "MultipleChoice"))
            {
                int correctCount = AssessmentQuestionOption.GetAll(connectionFactory)
                    .Count(option => option.AssessmentQuestionId == question.AssessmentQuestionId && option.IsCorrect);
                if (correctCount != 1)
                {
                    throw new InvalidOperationException(
                        "Every MultipleChoice question must have exactly one correct option before publishing.");
                }
            }
        }

        assessment.IsPublished = isPublished;
        return Assessment.Update(connectionFactory, assessment);
    }

    /// <summary>
    /// Reveals correct answers after the assessment is closed and all submitted attempts are graded.
    /// </summary>
    public bool RevealCorrectAnswers(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long actorPersonId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Assessment? assessment = Assessment.GetById(connectionFactory, assessmentId);
        if (assessment is null)
        {
            return false;
        }

        Course? course = Course.GetById(connectionFactory, assessment.CourseId);
        if (course is null ||
            !_authorizationService.IsSpaceOwner(connectionFactory, course.TeacherSpaceId, actorPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can reveal correct answers.");
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (assessment.ClosedAt is null || now < assessment.ClosedAt)
        {
            throw new InvalidOperationException("Correct answers can only be revealed after the assessment is closed.");
        }

        bool gradingPending = AssessmentAttempt.GetAll(connectionFactory).Any(attempt =>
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
            return Assessment.Update(connectionFactory, assessment);
        }

        return true;
    }

    public Assessment? GetById(DatabaseConnectionFactory connectionFactory, long assessmentId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Assessment.GetById(connectionFactory, assessmentId);
    }

    public List<Assessment> GetByCourse(DatabaseConnectionFactory connectionFactory, long courseId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Assessment.GetAll(connectionFactory)
            .Where(assessment => assessment.CourseId == courseId)
            .OrderBy(assessment => assessment.CreatedAt)
            .ToList();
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
}
