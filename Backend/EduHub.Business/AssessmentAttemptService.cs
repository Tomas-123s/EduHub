using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Runs student assessment attempts: starting, saving answers, auto-grading objective
/// answers, manual essay grading, and final attempt score calculation.
/// Submitted answers cannot be edited.
/// </summary>
public class AssessmentAttemptService
{
    private readonly AuthorizationService _authorizationService;
    private readonly AssessmentSectionGateService _gateService;

    public AssessmentAttemptService(
        AuthorizationService authorizationService,
        AssessmentSectionGateService gateService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        ArgumentNullException.ThrowIfNull(gateService);
        _authorizationService = authorizationService;
        _gateService = gateService;
    }

    /// <summary>
    /// Starts the single allowed attempt for an Active course enrollment in a published assessment.
    /// </summary>
    public async Task<long> StartAttemptAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long courseEnrollmentId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();

        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, assessmentId, cancellationToken: cancellationToken);
        if (assessment is null || !assessment.IsPublished)
        {
            throw new InvalidOperationException("The assessment does not exist or is not published.");
        }

        if (assessment.AvailableAt is not null && now < assessment.AvailableAt)
        {
            throw new InvalidOperationException("The assessment is not available yet.");
        }

        if (assessment.ClosedAt is not null && now >= assessment.ClosedAt)
        {
            throw new InvalidOperationException("The assessment is closed.");
        }

        Course? course = await Course.GetByIdAsync(connectionFactory, assessment.CourseId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted || !course.IsPublished)
        {
            throw new InvalidOperationException("The assessment's course is not available.");
        }

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, course.TeacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status != "Active")
        {
            throw new InvalidOperationException("The course's TeacherSpace is not active.");
        }

        CourseEnrollment? enrollment = await CourseEnrollment.GetByIdAsync(connectionFactory, courseEnrollmentId, cancellationToken: cancellationToken);
        if (enrollment is null ||
            enrollment.CourseId != course.CourseId ||
            enrollment.Status != "Active" ||
            enrollment.EndedAt is not null)
        {
            throw new InvalidOperationException(
                "Starting an assessment requires an Active enrollment in the assessment's course.");
        }

        SpaceMember? member = await SpaceMember.GetByIdAsync(connectionFactory, enrollment.SpaceMemberId, cancellationToken: cancellationToken);
        if (member is null ||
            member.Status != "Active" ||
            member.TeacherSpaceId != course.TeacherSpaceId ||
            await StudentProfile.GetByIdAsync(connectionFactory, member.PersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The enrollment does not belong to an Active student member.");
        }

        List<AssessmentAttempt> existingAttempts = await AssessmentAttempt.GetByAssessmentAndEnrollmentAsync(
            connectionFactory, assessmentId, courseEnrollmentId, cancellationToken);
        AssessmentSectionGate? gate = await _gateService.GetByAssessmentIdAsync(
            connectionFactory, assessmentId, cancellationToken);

        if (gate is null && existingAttempts.Count > 0)
        {
            throw new InvalidOperationException("This enrollment has already started its attempt for the assessment.");
        }

        if (existingAttempts.Any(attempt => attempt.Status == "InProgress"))
        {
            throw new InvalidOperationException("Finish the current attempt before starting another one.");
        }

        if (gate is not null)
        {
            bool hasPassed = existingAttempts.Any(attempt =>
                attempt.GradingStatus == "Complete" &&
                attempt.TotalMarks is > 0 &&
                (attempt.EarnedMarks ?? 0m) * 100m / attempt.TotalMarks.Value >= gate.RequiredScorePercentage);
            if (hasPassed)
            {
                throw new InvalidOperationException("This exam has already been passed and its section is unlocked.");
            }
        }

        int nextAttemptNumber = existingAttempts.Count == 0
            ? 1
            : existingAttempts.Max(attempt => (int)attempt.AttemptNumber) + 1;
        if (nextAttemptNumber > byte.MaxValue)
        {
            throw new InvalidOperationException("The maximum number of attempts for this exam has been reached.");
        }

        try
        {
            return await AssessmentAttempt.InsertAsync(
                connectionFactory,
                new AssessmentAttempt
                {
                    AssessmentId = assessmentId,
                    CourseEnrollmentId = courseEnrollmentId,
                    AttemptNumber = (byte)nextAttemptNumber,
                    StartedAt = now,
                    Status = "InProgress",
                    GradingStatus = "NotStarted"
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("Another attempt was started at the same time. Refresh and try again.", exception);
        }
    }

    /// <summary>
    /// Saves or replaces the student's answer for one question while the attempt is InProgress.
    /// The answer shape must match the question type.
    /// </summary>
    public async Task<long> SaveAnswerAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        long assessmentQuestionId,
        long? selectedOptionId = null,
        bool? booleanAnswer = null,
        string? essayText = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentAttempt? attempt = await AssessmentAttempt.GetByIdAsync(connectionFactory, assessmentAttemptId, cancellationToken: cancellationToken);
        if (attempt is null)
        {
            throw new InvalidOperationException("The assessment attempt does not exist.");
        }

        if (attempt.Status != "InProgress")
        {
            throw new InvalidOperationException("Answers cannot be changed after the attempt is submitted.");
        }

        DateTime now = DateTime.UtcNow;
        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, attempt.AssessmentId, cancellationToken: cancellationToken);
        if (assessment is null)
        {
            throw new InvalidOperationException("The attempt's assessment no longer exists.");
        }

        if (IsTimeExpired(assessment, attempt, now))
        {
            await ExpireAttemptAsync(connectionFactory, attempt, cancellationToken: cancellationToken);
            throw new InvalidOperationException("The assessment time limit has expired.");
        }

        AssessmentQuestion? question = await AssessmentQuestion.GetByIdAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken);
        if (question is null || question.AssessmentId != attempt.AssessmentId)
        {
            throw new InvalidOperationException("The question does not belong to the attempt's assessment.");
        }

        await ValidateAnswerShapeAsync(
            connectionFactory,
            question,
            selectedOptionId,
            booleanAnswer,
            essayText, cancellationToken: cancellationToken);

        StudentAnswer? existing = (await StudentAnswer.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).FirstOrDefault(answer =>
            answer.AssessmentAttemptId == assessmentAttemptId &&
            answer.AssessmentQuestionId == assessmentQuestionId);

        if (existing is null)
        {
            return await StudentAnswer.InsertAsync(
                connectionFactory,
                new StudentAnswer
                {
                    AssessmentAttemptId = assessmentAttemptId,
                    AssessmentQuestionId = assessmentQuestionId,
                    SelectedOptionId = selectedOptionId,
                    BooleanAnswer = booleanAnswer,
                    EssayText = essayText,
                    GradingStatus = "Pending"
                }, cancellationToken: cancellationToken);
        }

        existing.SelectedOptionId = selectedOptionId;
        existing.BooleanAnswer = booleanAnswer;
        existing.EssayText = essayText;
        existing.EarnedMarks = null;
        existing.IsCorrect = null;
        existing.GradingStatus = "Pending";
        existing.TeacherFeedback = null;
        existing.GradedAt = null;
        existing.GraderPersonId = null;
        existing.GraderNameSnapshot = null;
        await StudentAnswer.UpdateAsync(connectionFactory, existing, cancellationToken: cancellationToken);
        return existing.StudentAnswerId;
    }

    /// <summary>
    /// Submits an attempt, auto-grades MultipleChoice and TrueFalse answers, marks essay
    /// answers AwaitingManual, and calculates totals. Reruns are prevented.
    /// </summary>
    public async Task<AssessmentAttempt> SubmitAttemptAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentAttempt? attempt = await AssessmentAttempt.GetByIdAsync(connectionFactory, assessmentAttemptId, cancellationToken: cancellationToken);
        if (attempt is null)
        {
            throw new InvalidOperationException("The assessment attempt does not exist.");
        }

        if (attempt.Status != "InProgress")
        {
            throw new InvalidOperationException("Only an InProgress attempt can be submitted.");
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, attempt.AssessmentId, cancellationToken: cancellationToken);
        if (assessment is null)
        {
            throw new InvalidOperationException("The attempt's assessment no longer exists.");
        }

        if (IsTimeExpired(assessment, attempt, now))
        {
            await ExpireAttemptAsync(connectionFactory, attempt, cancellationToken: cancellationToken);
            throw new InvalidOperationException("The assessment time limit has expired.");
        }

        List<AssessmentQuestion> questions = (await AssessmentQuestion.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(question => question.AssessmentId == attempt.AssessmentId)
            .ToList();
        Dictionary<long, AssessmentQuestion> questionById = questions.ToDictionary(q => q.AssessmentQuestionId);
        decimal totalMarks = questions.Sum(question => question.MaximumMarks);

        List<StudentAnswer> answers = (await StudentAnswer.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(answer => answer.AssessmentAttemptId == assessmentAttemptId)
            .ToList();

        decimal earnedMarks = 0m;
        bool hasManualEssay = false;

        foreach (StudentAnswer answer in answers)
        {
            if (!questionById.TryGetValue(answer.AssessmentQuestionId, out AssessmentQuestion? question))
            {
                continue;
            }

            if (question.QuestionType == "Essay")
            {
                answer.EarnedMarks = null;
                answer.IsCorrect = null;
                answer.GradingStatus = "AwaitingManual";
                hasManualEssay = true;
            }
            else
            {
                bool isCorrect = await IsObjectiveAnswerCorrectAsync(connectionFactory, question, answer, cancellationToken: cancellationToken);
                decimal marks = isCorrect ? question.MaximumMarks : 0m;
                answer.IsCorrect = isCorrect;
                answer.EarnedMarks = marks;
                answer.GradingStatus = "AutoGraded";
                answer.GradedAt = now;
                earnedMarks += marks;
            }

            await StudentAnswer.UpdateAsync(connectionFactory, answer, cancellationToken: cancellationToken);
        }

        attempt.SubmittedAt = now;
        attempt.TotalMarks = totalMarks;
        attempt.EarnedMarks = earnedMarks;
        attempt.Status = hasManualEssay ? "Submitted" : "Graded";
        attempt.GradingStatus = hasManualEssay ? "PartiallyGraded" : "Complete";
        await AssessmentAttempt.UpdateAsync(connectionFactory, attempt, cancellationToken: cancellationToken);

        return await AssessmentAttempt.GetByIdAsync(connectionFactory, assessmentAttemptId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("The submitted attempt could not be reloaded.");
    }

    /// <summary>
    /// Manually grades an essay answer and recalculates the parent attempt status and totals.
    /// </summary>
    public async Task<bool> GradeEssayAnswerAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentAnswerId,
        long graderPersonId,
        decimal earnedMarks,
        string? feedback = null,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        StudentAnswer? answer = await StudentAnswer.GetByIdAsync(connectionFactory, studentAnswerId, cancellationToken: cancellationToken);
        if (answer is null)
        {
            return false;
        }

        if (answer.GradingStatus != "AwaitingManual" && answer.GradingStatus != "ManuallyGraded")
        {
            throw new InvalidOperationException("Only an essay answer can be graded manually.");
        }

        AssessmentQuestion? question = await AssessmentQuestion.GetByIdAsync(connectionFactory, answer.AssessmentQuestionId, cancellationToken: cancellationToken);
        if (question is null || question.QuestionType != "Essay")
        {
            throw new InvalidOperationException("The answer does not belong to an Essay question.");
        }

        if (earnedMarks < 0 || earnedMarks > question.MaximumMarks)
        {
            throw new ArgumentOutOfRangeException(
                nameof(earnedMarks),
                $"Essay marks must be between 0 and {question.MaximumMarks}.");
        }

        AssessmentAttempt? attempt = await AssessmentAttempt.GetByIdAsync(connectionFactory, answer.AssessmentAttemptId, cancellationToken: cancellationToken);
        if (attempt is null)
        {
            throw new InvalidOperationException("The answer's assessment attempt does not exist.");
        }

        if (attempt.Status != "Submitted" && attempt.Status != "Graded")
        {
            throw new InvalidOperationException("Essay grading requires a submitted attempt.");
        }

        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, attempt.AssessmentId, cancellationToken: cancellationToken);
        Course? course = assessment is null ? null : await Course.GetByIdAsync(connectionFactory, assessment.CourseId, cancellationToken: cancellationToken);
        if (course is null ||
            !await _authorizationService.IsSpaceOwnerAsync(connectionFactory, course.TeacherSpaceId, graderPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can grade essay answers.");
        }

        Person? grader = await Person.GetByIdAsync(connectionFactory, graderPersonId, cancellationToken: cancellationToken);
        if (grader is null)
        {
            throw new InvalidOperationException("The grading person does not exist.");
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();

        answer.EarnedMarks = earnedMarks;
        answer.GradingStatus = "ManuallyGraded";
        answer.TeacherFeedback = string.IsNullOrWhiteSpace(feedback) ? null : feedback.Trim();
        answer.GradedAt = now;
        answer.GraderPersonId = grader.PersonId;
        answer.GraderNameSnapshot = grader.FullName;
        await StudentAnswer.UpdateAsync(connectionFactory, answer, cancellationToken: cancellationToken);

        List<AssessmentQuestion> questions = (await AssessmentQuestion.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(item => item.AssessmentId == attempt.AssessmentId)
            .ToList();
        List<StudentAnswer> answers = (await StudentAnswer.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(item => item.AssessmentAttemptId == attempt.AssessmentAttemptId)
            .ToList();

        bool stillAwaitingManual = answers.Any(item => item.GradingStatus == "AwaitingManual");
        decimal totalMarks = questions.Sum(item => item.MaximumMarks);
        decimal totalEarned = answers.Sum(item => item.EarnedMarks ?? 0m);

        attempt.TotalMarks = totalMarks;
        attempt.EarnedMarks = totalEarned;
        attempt.Status = stillAwaitingManual ? "Submitted" : "Graded";
        attempt.GradingStatus = stillAwaitingManual ? "PartiallyGraded" : "Complete";
        await AssessmentAttempt.UpdateAsync(connectionFactory, attempt, cancellationToken: cancellationToken);

        return true;
    }

    /// <summary>
    /// Marks an InProgress attempt Expired when its optional time limit has passed.
    /// </summary>
    public async Task<bool> ExpireAttemptIfNeededAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentAttempt? attempt = await AssessmentAttempt.GetByIdAsync(connectionFactory, assessmentAttemptId, cancellationToken: cancellationToken);
        if (attempt is null || attempt.Status != "InProgress")
        {
            return false;
        }

        Assessment? assessment = await Assessment.GetByIdAsync(connectionFactory, attempt.AssessmentId, cancellationToken: cancellationToken);
        if (assessment is null)
        {
            return false;
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (!IsTimeExpired(assessment, attempt, now))
        {
            return false;
        }

        await ExpireAttemptAsync(connectionFactory, attempt, cancellationToken: cancellationToken);
        return true;
    }

    public async Task<AssessmentAttempt?> GetAttemptAsync(DatabaseConnectionFactory connectionFactory, long assessmentAttemptId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await AssessmentAttempt.GetByIdAsync(connectionFactory, assessmentAttemptId, cancellationToken: cancellationToken);
    }

    public async Task<List<AssessmentAttempt>> GetAttemptsForEnrollmentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await AssessmentAttempt.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(attempt => attempt.CourseEnrollmentId == courseEnrollmentId)
            .OrderByDescending(attempt => attempt.StartedAt)
            .ToList();
    }

    public async Task<List<StudentAnswer>> GetAnswersAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Dictionary<long, int> questionOrder = (await AssessmentQuestion.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .ToDictionary(question => question.AssessmentQuestionId, question => question.SortOrder);

        return (await StudentAnswer.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(answer => answer.AssessmentAttemptId == assessmentAttemptId)
            .OrderBy(answer => questionOrder.TryGetValue(answer.AssessmentQuestionId, out int order) ? order : int.MaxValue)
            .ToList();
    }

    private static async Task ValidateAnswerShapeAsync(
        DatabaseConnectionFactory connectionFactory,
        AssessmentQuestion question,
        long? selectedOptionId,
        bool? booleanAnswer,
        string? essayText,
        CancellationToken cancellationToken = default)
    {
        if (question.QuestionType == "MultipleChoice")
        {
            if (selectedOptionId is null || booleanAnswer is not null || !string.IsNullOrWhiteSpace(essayText))
            {
                throw new ArgumentException("A MultipleChoice answer requires only a selected option.");
            }

            AssessmentQuestionOption? option =
                await AssessmentQuestionOption.GetByIdAsync(connectionFactory, selectedOptionId.Value, cancellationToken: cancellationToken);
            if (option is null || option.AssessmentQuestionId != question.AssessmentQuestionId)
            {
                throw new InvalidOperationException("The selected option does not belong to this question.");
            }
        }
        else if (question.QuestionType == "TrueFalse")
        {
            if (booleanAnswer is null || selectedOptionId is not null || !string.IsNullOrWhiteSpace(essayText))
            {
                throw new ArgumentException("A TrueFalse answer requires only a Boolean answer.");
            }
        }
        else if (question.QuestionType == "Essay")
        {
            if (string.IsNullOrWhiteSpace(essayText) || selectedOptionId is not null || booleanAnswer is not null)
            {
                throw new ArgumentException("An Essay answer requires only essay text.");
            }
        }
        else
        {
            throw new InvalidOperationException("Unsupported question type.");
        }
    }

    private static async Task<bool> IsObjectiveAnswerCorrectAsync(
        DatabaseConnectionFactory connectionFactory,
        AssessmentQuestion question,
        StudentAnswer answer,
        CancellationToken cancellationToken = default)
    {
        if (question.QuestionType == "MultipleChoice")
        {
            if (answer.SelectedOptionId is null)
            {
                return false;
            }

            AssessmentQuestionOption? option =
                await AssessmentQuestionOption.GetByIdAsync(connectionFactory, answer.SelectedOptionId.Value, cancellationToken: cancellationToken);
            return option is not null &&
                   option.AssessmentQuestionId == question.AssessmentQuestionId &&
                   option.IsCorrect;
        }

        if (question.QuestionType == "TrueFalse")
        {
            return question.TrueFalseCorrectAnswer is not null &&
                   answer.BooleanAnswer == question.TrueFalseCorrectAnswer;
        }

        return false;
    }

    private static bool IsTimeExpired(
        Assessment assessment,
        AssessmentAttempt attempt,
        DateTime nowUtc)
    {
        if (assessment.TimeLimitMinutes is null)
        {
            return false;
        }

        DateTime deadline = attempt.StartedAt.AddMinutes(assessment.TimeLimitMinutes.Value);
        return nowUtc > deadline;
    }

    private static async Task ExpireAttemptAsync(
        DatabaseConnectionFactory connectionFactory,
        AssessmentAttempt attempt,
        CancellationToken cancellationToken = default)
    {
        attempt.Status = "Expired";
        await AssessmentAttempt.UpdateAsync(connectionFactory, attempt, cancellationToken: cancellationToken);
    }
}
