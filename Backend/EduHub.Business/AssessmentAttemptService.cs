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

    public AssessmentAttemptService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Starts the single allowed attempt for an Active course enrollment in a published assessment.
    /// </summary>
    public long StartAttempt(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long courseEnrollmentId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();

        Assessment? assessment = Assessment.GetById(connectionFactory, assessmentId);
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

        Course? course = Course.GetById(connectionFactory, assessment.CourseId);
        if (course is null || course.IsDeleted || !course.IsPublished)
        {
            throw new InvalidOperationException("The assessment's course is not available.");
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, course.TeacherSpaceId);
        if (space is null || space.Status != "Active")
        {
            throw new InvalidOperationException("The course's TeacherSpace is not active.");
        }

        CourseEnrollment? enrollment = CourseEnrollment.GetById(connectionFactory, courseEnrollmentId);
        if (enrollment is null ||
            enrollment.CourseId != course.CourseId ||
            enrollment.Status != "Active" ||
            enrollment.EndedAt is not null)
        {
            throw new InvalidOperationException(
                "Starting an assessment requires an Active enrollment in the assessment's course.");
        }

        SpaceMember? member = SpaceMember.GetById(connectionFactory, enrollment.SpaceMemberId);
        if (member is null ||
            member.Status != "Active" ||
            member.TeacherSpaceId != course.TeacherSpaceId ||
            StudentProfile.GetById(connectionFactory, member.PersonId) is null)
        {
            throw new InvalidOperationException("The enrollment does not belong to an Active student member.");
        }

        bool alreadyAttempted = AssessmentAttempt.GetAll(connectionFactory).Any(attempt =>
            attempt.AssessmentId == assessmentId &&
            attempt.CourseEnrollmentId == courseEnrollmentId);
        if (alreadyAttempted)
        {
            throw new InvalidOperationException("This enrollment has already started its attempt for the assessment.");
        }

        return AssessmentAttempt.Insert(
            connectionFactory,
            new AssessmentAttempt
            {
                AssessmentId = assessmentId,
                CourseEnrollmentId = courseEnrollmentId,
                AttemptNumber = 1,
                StartedAt = now,
                Status = "InProgress",
                GradingStatus = "NotStarted"
            });
    }

    /// <summary>
    /// Saves or replaces the student's answer for one question while the attempt is InProgress.
    /// The answer shape must match the question type.
    /// </summary>
    public long SaveAnswer(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        long assessmentQuestionId,
        long? selectedOptionId = null,
        bool? booleanAnswer = null,
        string? essayText = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentAttempt? attempt = AssessmentAttempt.GetById(connectionFactory, assessmentAttemptId);
        if (attempt is null)
        {
            throw new InvalidOperationException("The assessment attempt does not exist.");
        }

        if (attempt.Status != "InProgress")
        {
            throw new InvalidOperationException("Answers cannot be changed after the attempt is submitted.");
        }

        DateTime now = DateTime.UtcNow;
        Assessment? assessment = Assessment.GetById(connectionFactory, attempt.AssessmentId);
        if (assessment is null)
        {
            throw new InvalidOperationException("The attempt's assessment no longer exists.");
        }

        if (IsTimeExpired(assessment, attempt, now))
        {
            ExpireAttempt(connectionFactory, attempt);
            throw new InvalidOperationException("The assessment time limit has expired.");
        }

        AssessmentQuestion? question = AssessmentQuestion.GetById(connectionFactory, assessmentQuestionId);
        if (question is null || question.AssessmentId != attempt.AssessmentId)
        {
            throw new InvalidOperationException("The question does not belong to the attempt's assessment.");
        }

        ValidateAnswerShape(
            connectionFactory,
            question,
            selectedOptionId,
            booleanAnswer,
            essayText);

        StudentAnswer? existing = StudentAnswer.GetAll(connectionFactory).FirstOrDefault(answer =>
            answer.AssessmentAttemptId == assessmentAttemptId &&
            answer.AssessmentQuestionId == assessmentQuestionId);

        if (existing is null)
        {
            return StudentAnswer.Insert(
                connectionFactory,
                new StudentAnswer
                {
                    AssessmentAttemptId = assessmentAttemptId,
                    AssessmentQuestionId = assessmentQuestionId,
                    SelectedOptionId = selectedOptionId,
                    BooleanAnswer = booleanAnswer,
                    EssayText = essayText,
                    GradingStatus = "Pending"
                });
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
        StudentAnswer.Update(connectionFactory, existing);
        return existing.StudentAnswerId;
    }

    /// <summary>
    /// Submits an attempt, auto-grades MultipleChoice and TrueFalse answers, marks essay
    /// answers AwaitingManual, and calculates totals. Reruns are prevented.
    /// </summary>
    public AssessmentAttempt SubmitAttempt(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentAttempt? attempt = AssessmentAttempt.GetById(connectionFactory, assessmentAttemptId);
        if (attempt is null)
        {
            throw new InvalidOperationException("The assessment attempt does not exist.");
        }

        if (attempt.Status != "InProgress")
        {
            throw new InvalidOperationException("Only an InProgress attempt can be submitted.");
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        Assessment? assessment = Assessment.GetById(connectionFactory, attempt.AssessmentId);
        if (assessment is null)
        {
            throw new InvalidOperationException("The attempt's assessment no longer exists.");
        }

        if (IsTimeExpired(assessment, attempt, now))
        {
            ExpireAttempt(connectionFactory, attempt);
            throw new InvalidOperationException("The assessment time limit has expired.");
        }

        List<AssessmentQuestion> questions = AssessmentQuestion.GetAll(connectionFactory)
            .Where(question => question.AssessmentId == attempt.AssessmentId)
            .ToList();
        Dictionary<long, AssessmentQuestion> questionById = questions.ToDictionary(q => q.AssessmentQuestionId);
        decimal totalMarks = questions.Sum(question => question.MaximumMarks);

        List<StudentAnswer> answers = StudentAnswer.GetAll(connectionFactory)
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
                bool isCorrect = IsObjectiveAnswerCorrect(connectionFactory, question, answer);
                decimal marks = isCorrect ? question.MaximumMarks : 0m;
                answer.IsCorrect = isCorrect;
                answer.EarnedMarks = marks;
                answer.GradingStatus = "AutoGraded";
                answer.GradedAt = now;
                earnedMarks += marks;
            }

            StudentAnswer.Update(connectionFactory, answer);
        }

        attempt.SubmittedAt = now;
        attempt.TotalMarks = totalMarks;
        attempt.EarnedMarks = earnedMarks;
        attempt.Status = hasManualEssay ? "Submitted" : "Graded";
        attempt.GradingStatus = hasManualEssay ? "PartiallyGraded" : "Complete";
        AssessmentAttempt.Update(connectionFactory, attempt);

        return AssessmentAttempt.GetById(connectionFactory, assessmentAttemptId)
            ?? throw new InvalidOperationException("The submitted attempt could not be reloaded.");
    }

    /// <summary>
    /// Manually grades an essay answer and recalculates the parent attempt status and totals.
    /// </summary>
    public bool GradeEssayAnswer(
        DatabaseConnectionFactory connectionFactory,
        long studentAnswerId,
        long graderPersonId,
        decimal earnedMarks,
        string? feedback = null,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        StudentAnswer? answer = StudentAnswer.GetById(connectionFactory, studentAnswerId);
        if (answer is null)
        {
            return false;
        }

        if (answer.GradingStatus != "AwaitingManual" && answer.GradingStatus != "ManuallyGraded")
        {
            throw new InvalidOperationException("Only an essay answer can be graded manually.");
        }

        AssessmentQuestion? question = AssessmentQuestion.GetById(connectionFactory, answer.AssessmentQuestionId);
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

        AssessmentAttempt? attempt = AssessmentAttempt.GetById(connectionFactory, answer.AssessmentAttemptId);
        if (attempt is null)
        {
            throw new InvalidOperationException("The answer's assessment attempt does not exist.");
        }

        if (attempt.Status != "Submitted" && attempt.Status != "Graded")
        {
            throw new InvalidOperationException("Essay grading requires a submitted attempt.");
        }

        Assessment? assessment = Assessment.GetById(connectionFactory, attempt.AssessmentId);
        Course? course = assessment is null ? null : Course.GetById(connectionFactory, assessment.CourseId);
        if (course is null ||
            !_authorizationService.IsSpaceOwner(connectionFactory, course.TeacherSpaceId, graderPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can grade essay answers.");
        }

        Person? grader = Person.GetById(connectionFactory, graderPersonId);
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
        StudentAnswer.Update(connectionFactory, answer);

        List<AssessmentQuestion> questions = AssessmentQuestion.GetAll(connectionFactory)
            .Where(item => item.AssessmentId == attempt.AssessmentId)
            .ToList();
        List<StudentAnswer> answers = StudentAnswer.GetAll(connectionFactory)
            .Where(item => item.AssessmentAttemptId == attempt.AssessmentAttemptId)
            .ToList();

        bool stillAwaitingManual = answers.Any(item => item.GradingStatus == "AwaitingManual");
        decimal totalMarks = questions.Sum(item => item.MaximumMarks);
        decimal totalEarned = answers.Sum(item => item.EarnedMarks ?? 0m);

        attempt.TotalMarks = totalMarks;
        attempt.EarnedMarks = totalEarned;
        attempt.Status = stillAwaitingManual ? "Submitted" : "Graded";
        attempt.GradingStatus = stillAwaitingManual ? "PartiallyGraded" : "Complete";
        AssessmentAttempt.Update(connectionFactory, attempt);

        return true;
    }

    /// <summary>
    /// Marks an InProgress attempt Expired when its optional time limit has passed.
    /// </summary>
    public bool ExpireAttemptIfNeeded(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentAttempt? attempt = AssessmentAttempt.GetById(connectionFactory, assessmentAttemptId);
        if (attempt is null || attempt.Status != "InProgress")
        {
            return false;
        }

        Assessment? assessment = Assessment.GetById(connectionFactory, attempt.AssessmentId);
        if (assessment is null)
        {
            return false;
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (!IsTimeExpired(assessment, attempt, now))
        {
            return false;
        }

        ExpireAttempt(connectionFactory, attempt);
        return true;
    }

    public AssessmentAttempt? GetAttempt(DatabaseConnectionFactory connectionFactory, long assessmentAttemptId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return AssessmentAttempt.GetById(connectionFactory, assessmentAttemptId);
    }

    public List<AssessmentAttempt> GetAttemptsForEnrollment(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return AssessmentAttempt.GetAll(connectionFactory)
            .Where(attempt => attempt.CourseEnrollmentId == courseEnrollmentId)
            .OrderByDescending(attempt => attempt.StartedAt)
            .ToList();
    }

    public List<StudentAnswer> GetAnswers(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Dictionary<long, int> questionOrder = AssessmentQuestion.GetAll(connectionFactory)
            .ToDictionary(question => question.AssessmentQuestionId, question => question.SortOrder);

        return StudentAnswer.GetAll(connectionFactory)
            .Where(answer => answer.AssessmentAttemptId == assessmentAttemptId)
            .OrderBy(answer => questionOrder.TryGetValue(answer.AssessmentQuestionId, out int order) ? order : int.MaxValue)
            .ToList();
    }

    private static void ValidateAnswerShape(
        DatabaseConnectionFactory connectionFactory,
        AssessmentQuestion question,
        long? selectedOptionId,
        bool? booleanAnswer,
        string? essayText)
    {
        if (question.QuestionType == "MultipleChoice")
        {
            if (selectedOptionId is null || booleanAnswer is not null || !string.IsNullOrWhiteSpace(essayText))
            {
                throw new ArgumentException("A MultipleChoice answer requires only a selected option.");
            }

            AssessmentQuestionOption? option =
                AssessmentQuestionOption.GetById(connectionFactory, selectedOptionId.Value);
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

    private static bool IsObjectiveAnswerCorrect(
        DatabaseConnectionFactory connectionFactory,
        AssessmentQuestion question,
        StudentAnswer answer)
    {
        if (question.QuestionType == "MultipleChoice")
        {
            if (answer.SelectedOptionId is null)
            {
                return false;
            }

            AssessmentQuestionOption? option =
                AssessmentQuestionOption.GetById(connectionFactory, answer.SelectedOptionId.Value);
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

    private static void ExpireAttempt(
        DatabaseConnectionFactory connectionFactory,
        AssessmentAttempt attempt)
    {
        attempt.Status = "Expired";
        AssessmentAttempt.Update(connectionFactory, attempt);
    }
}
