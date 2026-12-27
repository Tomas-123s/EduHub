using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages assessment questions, MultipleChoice options, and question images.
/// MultipleChoice questions use exactly one correct option.
/// </summary>
public class AssessmentQuestionService
{
    private static readonly string[] AllowedTypes = { "MultipleChoice", "TrueFalse", "Essay" };

    public long AddQuestion(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        string questionType,
        string questionText,
        int sortOrder,
        decimal maximumMarks,
        bool? trueFalseCorrectAnswer = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (Assessment.GetById(connectionFactory, assessmentId) is null)
        {
            throw new InvalidOperationException("The assessment does not exist.");
        }

        string cleanType = ValidateType(questionType);
        string cleanText = ValidateQuestionText(questionText);
        ValidateQuestionFields(cleanType, sortOrder, maximumMarks, trueFalseCorrectAnswer);

        bool orderUsed = AssessmentQuestion.GetAll(connectionFactory).Any(question =>
            question.AssessmentId == assessmentId && question.SortOrder == sortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another question in this assessment already uses that SortOrder.");
        }

        return AssessmentQuestion.Insert(
            connectionFactory,
            new AssessmentQuestion
            {
                AssessmentId = assessmentId,
                QuestionType = cleanType,
                QuestionText = cleanText,
                SortOrder = sortOrder,
                MaximumMarks = maximumMarks,
                TrueFalseCorrectAnswer = cleanType == "TrueFalse" ? trueFalseCorrectAnswer : null
            });
    }

    public bool UpdateQuestion(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        string questionType,
        string questionText,
        int sortOrder,
        decimal maximumMarks,
        bool? trueFalseCorrectAnswer = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestion? question = AssessmentQuestion.GetById(connectionFactory, assessmentQuestionId);
        if (question is null)
        {
            return false;
        }

        string cleanType = ValidateType(questionType);
        string cleanText = ValidateQuestionText(questionText);
        ValidateQuestionFields(cleanType, sortOrder, maximumMarks, trueFalseCorrectAnswer);

        if (cleanType != question.QuestionType)
        {
            bool hasAnswers = StudentAnswer.GetAll(connectionFactory)
                .Any(answer => answer.AssessmentQuestionId == assessmentQuestionId);
            if (hasAnswers)
            {
                throw new InvalidOperationException(
                    "The question type cannot be changed after student answers exist.");
            }

            bool hasOptions = AssessmentQuestionOption.GetAll(connectionFactory)
                .Any(option => option.AssessmentQuestionId == assessmentQuestionId);
            if (hasOptions && cleanType != "MultipleChoice")
            {
                throw new InvalidOperationException(
                    "Remove the MultipleChoice options before changing the question type.");
            }
        }

        bool orderUsed = AssessmentQuestion.GetAll(connectionFactory).Any(item =>
            item.AssessmentId == question.AssessmentId &&
            item.AssessmentQuestionId != assessmentQuestionId &&
            item.SortOrder == sortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another question in this assessment already uses that SortOrder.");
        }

        question.QuestionType = cleanType;
        question.QuestionText = cleanText;
        question.SortOrder = sortOrder;
        question.MaximumMarks = maximumMarks;
        question.TrueFalseCorrectAnswer = cleanType == "TrueFalse" ? trueFalseCorrectAnswer : null;
        return AssessmentQuestion.Update(connectionFactory, question);
    }

    /// <summary>
    /// Deletes a question only when no student answers reference it.
    /// Its options and images are removed with it.
    /// </summary>
    public bool DeleteQuestion(DatabaseConnectionFactory connectionFactory, long assessmentQuestionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestion? question = AssessmentQuestion.GetById(connectionFactory, assessmentQuestionId);
        if (question is null)
        {
            return false;
        }

        bool hasAnswers = StudentAnswer.GetAll(connectionFactory)
            .Any(answer => answer.AssessmentQuestionId == assessmentQuestionId);
        if (hasAnswers)
        {
            throw new InvalidOperationException(
                "A question with recorded student answers cannot be deleted.");
        }

        List<AssessmentQuestionOption> options = AssessmentQuestionOption.GetAll(connectionFactory)
            .Where(option => option.AssessmentQuestionId == assessmentQuestionId)
            .ToList();
        foreach (AssessmentQuestionOption option in options)
        {
            AssessmentQuestionOption.Delete(connectionFactory, option.AssessmentQuestionOptionId);
        }

        List<AssessmentQuestionImage> images = AssessmentQuestionImage.GetAll(connectionFactory)
            .Where(image => image.AssessmentQuestionId == assessmentQuestionId)
            .ToList();
        foreach (AssessmentQuestionImage image in images)
        {
            AssessmentQuestionImage.Delete(connectionFactory, image.AssessmentQuestionImageId);
        }

        return AssessmentQuestion.Delete(connectionFactory, assessmentQuestionId);
    }

    public long AddOption(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        string optionText,
        int sortOrder,
        bool isCorrect)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestion question = GetMultipleChoiceQuestion(connectionFactory, assessmentQuestionId);
        string cleanText = ValidateOptionText(optionText);
        ValidateOptionOrderAndCorrectness(connectionFactory, question.AssessmentQuestionId, sortOrder, isCorrect, null);

        return AssessmentQuestionOption.Insert(
            connectionFactory,
            new AssessmentQuestionOption
            {
                AssessmentQuestionId = question.AssessmentQuestionId,
                OptionText = cleanText,
                SortOrder = sortOrder,
                IsCorrect = isCorrect
            });
    }

    public bool UpdateOption(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionOptionId,
        string optionText,
        int sortOrder,
        bool isCorrect)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestionOption? option =
            AssessmentQuestionOption.GetById(connectionFactory, assessmentQuestionOptionId);
        if (option is null)
        {
            return false;
        }

        GetMultipleChoiceQuestion(connectionFactory, option.AssessmentQuestionId);
        string cleanText = ValidateOptionText(optionText);
        ValidateOptionOrderAndCorrectness(
            connectionFactory,
            option.AssessmentQuestionId,
            sortOrder,
            isCorrect,
            assessmentQuestionOptionId);

        option.OptionText = cleanText;
        option.SortOrder = sortOrder;
        option.IsCorrect = isCorrect;
        return AssessmentQuestionOption.Update(connectionFactory, option);
    }

    /// <summary>
    /// Marks one option as the single correct option for its question.
    /// Other options are cleared first to respect the filtered unique index.
    /// </summary>
    public bool SetCorrectOption(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        long assessmentQuestionOptionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        GetMultipleChoiceQuestion(connectionFactory, assessmentQuestionId);

        List<AssessmentQuestionOption> options = AssessmentQuestionOption.GetAll(connectionFactory)
            .Where(option => option.AssessmentQuestionId == assessmentQuestionId)
            .ToList();
        AssessmentQuestionOption? target = options
            .FirstOrDefault(option => option.AssessmentQuestionOptionId == assessmentQuestionOptionId);
        if (target is null)
        {
            throw new InvalidOperationException("The option does not belong to this question.");
        }

        foreach (AssessmentQuestionOption option in options.Where(item =>
                     item.IsCorrect && item.AssessmentQuestionOptionId != assessmentQuestionOptionId))
        {
            option.IsCorrect = false;
            AssessmentQuestionOption.Update(connectionFactory, option);
        }

        if (!target.IsCorrect)
        {
            target.IsCorrect = true;
            return AssessmentQuestionOption.Update(connectionFactory, target);
        }

        return true;
    }

    public bool DeleteOption(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionOptionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestionOption? option =
            AssessmentQuestionOption.GetById(connectionFactory, assessmentQuestionOptionId);
        if (option is null)
        {
            return false;
        }

        bool selectedByStudent = StudentAnswer.GetAll(connectionFactory)
            .Any(answer => answer.SelectedOptionId == assessmentQuestionOptionId);
        if (selectedByStudent)
        {
            throw new InvalidOperationException(
                "An option selected by a student answer cannot be deleted.");
        }

        return AssessmentQuestionOption.Delete(connectionFactory, assessmentQuestionOptionId);
    }

    public long AddImage(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        byte[] imageData,
        string imageContentType,
        string originalFileName,
        int sortOrder)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (AssessmentQuestion.GetById(connectionFactory, assessmentQuestionId) is null)
        {
            throw new InvalidOperationException("The assessment question does not exist.");
        }

        if (imageData is null || imageData.Length == 0)
        {
            throw new ArgumentException("Question image data is required.", nameof(imageData));
        }

        if (string.IsNullOrWhiteSpace(imageContentType) || imageContentType.Trim().Length > 100)
        {
            throw new ArgumentException(
                "Image content type is required and must be 100 characters or fewer.",
                nameof(imageContentType));
        }

        if (string.IsNullOrWhiteSpace(originalFileName) || originalFileName.Trim().Length > 255)
        {
            throw new ArgumentException(
                "Original file name is required and must be 255 characters or fewer.",
                nameof(originalFileName));
        }

        if (sortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder), "Sort order cannot be negative.");
        }

        bool orderUsed = AssessmentQuestionImage.GetAll(connectionFactory).Any(image =>
            image.AssessmentQuestionId == assessmentQuestionId && image.SortOrder == sortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another image for this question already uses that SortOrder.");
        }

        return AssessmentQuestionImage.Insert(
            connectionFactory,
            new AssessmentQuestionImage
            {
                AssessmentQuestionId = assessmentQuestionId,
                ImageData = imageData,
                ImageContentType = imageContentType.Trim(),
                OriginalFileName = originalFileName.Trim(),
                SortOrder = sortOrder
            });
    }

    public bool DeleteImage(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionImageId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return AssessmentQuestionImage.Delete(connectionFactory, assessmentQuestionImageId);
    }

    public List<AssessmentQuestion> GetQuestions(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return AssessmentQuestion.GetAll(connectionFactory)
            .Where(question => question.AssessmentId == assessmentId)
            .OrderBy(question => question.SortOrder)
            .ToList();
    }

    public List<AssessmentQuestionOption> GetOptions(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return AssessmentQuestionOption.GetAll(connectionFactory)
            .Where(option => option.AssessmentQuestionId == assessmentQuestionId)
            .OrderBy(option => option.SortOrder)
            .ToList();
    }

    public List<AssessmentQuestionImage> GetImages(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return AssessmentQuestionImage.GetAll(connectionFactory)
            .Where(image => image.AssessmentQuestionId == assessmentQuestionId)
            .OrderBy(image => image.SortOrder)
            .ToList();
    }

    private static AssessmentQuestion GetMultipleChoiceQuestion(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId)
    {
        AssessmentQuestion? question = AssessmentQuestion.GetById(connectionFactory, assessmentQuestionId);
        if (question is null)
        {
            throw new InvalidOperationException("The assessment question does not exist.");
        }

        if (question.QuestionType != "MultipleChoice")
        {
            throw new InvalidOperationException("Options are supported only on MultipleChoice questions.");
        }

        return question;
    }

    private static void ValidateOptionOrderAndCorrectness(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        int sortOrder,
        bool isCorrect,
        long? existingOptionId)
    {
        if (sortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder), "Sort order cannot be negative.");
        }

        List<AssessmentQuestionOption> existingOptions = AssessmentQuestionOption.GetAll(connectionFactory)
            .Where(option => option.AssessmentQuestionId == assessmentQuestionId)
            .ToList();

        bool orderUsed = existingOptions.Any(option =>
            option.SortOrder == sortOrder &&
            option.AssessmentQuestionOptionId != existingOptionId);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another option for this question already uses that SortOrder.");
        }

        bool anotherCorrect = existingOptions.Any(option =>
            option.IsCorrect &&
            option.AssessmentQuestionOptionId != existingOptionId);
        if (isCorrect && anotherCorrect)
        {
            throw new InvalidOperationException(
                "A MultipleChoice question can have only one correct option. Use SetCorrectOption to change it.");
        }
    }

    private static void ValidateQuestionFields(
        string questionType,
        int sortOrder,
        decimal maximumMarks,
        bool? trueFalseCorrectAnswer)
    {
        if (sortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder), "Sort order cannot be negative.");
        }

        if (maximumMarks < 0)
        {
            throw new ArgumentException("Maximum marks cannot be negative.", nameof(maximumMarks));
        }

        if (questionType == "TrueFalse" && trueFalseCorrectAnswer is null)
        {
            throw new ArgumentException(
                "A TrueFalse question requires the correct Boolean answer.",
                nameof(trueFalseCorrectAnswer));
        }

        if (questionType != "TrueFalse" && trueFalseCorrectAnswer is not null)
        {
            throw new ArgumentException(
                "Only TrueFalse questions can have a Boolean correct answer.",
                nameof(trueFalseCorrectAnswer));
        }
    }

    private static string ValidateType(string? questionType)
    {
        string clean = questionType?.Trim() ?? string.Empty;
        if (!AllowedTypes.Contains(clean))
        {
            throw new ArgumentException(
                "Question type must be MultipleChoice, TrueFalse, or Essay.",
                nameof(questionType));
        }

        return clean;
    }

    private static string ValidateQuestionText(string? questionText)
    {
        string clean = questionText?.Trim() ?? string.Empty;
        if (clean.Length == 0)
        {
            throw new ArgumentException("Question text is required.", nameof(questionText));
        }

        return clean;
    }

    private static string ValidateOptionText(string? optionText)
    {
        string clean = optionText?.Trim() ?? string.Empty;
        if (clean.Length == 0 || clean.Length > 1000)
        {
            throw new ArgumentException(
                "Option text is required and must be 1000 characters or fewer.",
                nameof(optionText));
        }

        return clean;
    }
}
