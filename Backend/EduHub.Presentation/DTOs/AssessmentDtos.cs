namespace EduHub.Presentation.DTOs;

public record CreateAssessmentRequest(
    long CourseId,
    string Title,
    string? Description,
    string AssessmentType,
    short? TimeLimitMinutes = null,
    bool RandomizeQuestions = false,
    bool RandomizeOptions = false,
    DateTime? AvailableAt = null,
    DateTime? ClosedAt = null,
    long? CourseSectionId = null,
    long? LessonId = null);

public record UpdateAssessmentRequest(
    string Title,
    string? Description,
    string AssessmentType,
    short? TimeLimitMinutes = null,
    bool RandomizeQuestions = false,
    bool RandomizeOptions = false,
    DateTime? AvailableAt = null,
    DateTime? ClosedAt = null,
    long? CourseSectionId = null,
    long? LessonId = null);

public record QuestionRequest(
    string QuestionType,
    string QuestionText,
    int SortOrder,
    decimal MaximumMarks,
    bool? TrueFalseCorrectAnswer = null);

public record OptionRequest(string OptionText, int SortOrder, bool IsCorrect);

public record StartAttemptRequest(long CourseEnrollmentId);

public record SaveAnswerRequest(
    long AssessmentQuestionId,
    long? SelectedOptionId = null,
    bool? BooleanAnswer = null,
    string? EssayText = null);

public record GradeEssayAnswerRequest(decimal EarnedMarks, string? Feedback = null);

public record SetAssessmentSectionGateRequest(long CourseSectionId, decimal RequiredScorePercentage);
