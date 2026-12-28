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

    public async Task<long> AddQuestionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        string questionType,
        string questionText,
        int sortOrder,
        decimal maximumMarks,
        bool? trueFalseCorrectAnswer = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (await Assessment.GetByIdAsync(connectionFactory, assessmentId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The assessment does not exist.");
        }

        string cleanType = ValidateType(questionType);
        string cleanText = ValidateQuestionText(questionText);
        ValidateQuestionFields(cleanType, sortOrder, maximumMarks, trueFalseCorrectAnswer);

        bool orderUsed = (await AssessmentQuestion.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).Any(question =>
            question.AssessmentId == assessmentId && question.SortOrder == sortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another question in this assessment already uses that SortOrder.");
        }

        return await AssessmentQuestion.InsertAsync(
            connectionFactory,
            new AssessmentQuestion
            {
                AssessmentId = assessmentId,
                QuestionType = cleanType,
                QuestionText = cleanText,
                SortOrder = sortOrder,
                MaximumMarks = maximumMarks,
                TrueFalseCorrectAnswer = cleanType == "TrueFalse" ? trueFalseCorrectAnswer : null
            }, cancellationToken: cancellationToken);
    }

    public async Task<bool> UpdateQuestionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        string questionType,
        string questionText,
        int sortOrder,
        decimal maximumMarks,
        bool? trueFalseCorrectAnswer = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestion? question = await AssessmentQuestion.GetByIdAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken);
        if (question is null)
        {
            return false;
        }

        string cleanType = ValidateType(questionType);
        string cleanText = ValidateQuestionText(questionText);
        ValidateQuestionFields(cleanType, sortOrder, maximumMarks, trueFalseCorrectAnswer);

        if (cleanType != question.QuestionType)
        {
            bool hasAnswers = (await StudentAnswer.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
                .Any(answer => answer.AssessmentQuestionId == assessmentQuestionId);
            if (hasAnswers)
            {
                throw new InvalidOperationException(
                    "The question type cannot be changed after student answers exist.");
            }

            bool hasOptions = (await AssessmentQuestionOption.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
                .Any(option => option.AssessmentQuestionId == assessmentQuestionId);
            if (hasOptions && cleanType != "MultipleChoice")
            {
                throw new InvalidOperationException(
                    "Remove the MultipleChoice options before changing the question type.");
            }
        }

        bool orderUsed = (await AssessmentQuestion.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).Any(item =>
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
        return await AssessmentQuestion.UpdateAsync(connectionFactory, question, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Deletes a question only when no student answers reference it.
    /// Its options and images are removed with it.
    /// </summary>
    public async Task<bool> DeleteQuestionAsync(DatabaseConnectionFactory connectionFactory, long assessmentQuestionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestion? question = await AssessmentQuestion.GetByIdAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken);
        if (question is null)
        {
            return false;
        }

        bool hasAnswers = (await StudentAnswer.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Any(answer => answer.AssessmentQuestionId == assessmentQuestionId);
        if (hasAnswers)
        {
            throw new InvalidOperationException(
                "A question with recorded student answers cannot be deleted.");
        }

        List<AssessmentQuestionOption> options = (await AssessmentQuestionOption.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(option => option.AssessmentQuestionId == assessmentQuestionId)
            .ToList();
        foreach (AssessmentQuestionOption option in options)
        {
            await AssessmentQuestionOption.DeleteAsync(connectionFactory, option.AssessmentQuestionOptionId, cancellationToken: cancellationToken);
        }

        List<AssessmentQuestionImage> images = (await AssessmentQuestionImage.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(image => image.AssessmentQuestionId == assessmentQuestionId)
            .ToList();
        foreach (AssessmentQuestionImage image in images)
        {
            await AssessmentQuestionImage.DeleteAsync(connectionFactory, image.AssessmentQuestionImageId, cancellationToken: cancellationToken);
        }

        return await AssessmentQuestion.DeleteAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken);
    }

    public async Task<long> AddOptionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        string optionText,
        int sortOrder,
        bool isCorrect,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestion question = await GetMultipleChoiceQuestionAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken);
        string cleanText = ValidateOptionText(optionText);
        await ValidateOptionOrderAndCorrectnessAsync(connectionFactory, question.AssessmentQuestionId, sortOrder, isCorrect, null, cancellationToken: cancellationToken);

        return await AssessmentQuestionOption.InsertAsync(
            connectionFactory,
            new AssessmentQuestionOption
            {
                AssessmentQuestionId = question.AssessmentQuestionId,
                OptionText = cleanText,
                SortOrder = sortOrder,
                IsCorrect = isCorrect
            }, cancellationToken: cancellationToken);
    }

    public async Task<bool> UpdateOptionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionOptionId,
        string optionText,
        int sortOrder,
        bool isCorrect,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestionOption? option =
            await AssessmentQuestionOption.GetByIdAsync(connectionFactory, assessmentQuestionOptionId, cancellationToken: cancellationToken);
        if (option is null)
        {
            return false;
        }

        await GetMultipleChoiceQuestionAsync(connectionFactory, option.AssessmentQuestionId, cancellationToken: cancellationToken);
        string cleanText = ValidateOptionText(optionText);
        await ValidateOptionOrderAndCorrectnessAsync(
            connectionFactory,
            option.AssessmentQuestionId,
            sortOrder,
            isCorrect,
            assessmentQuestionOptionId, cancellationToken: cancellationToken);

        option.OptionText = cleanText;
        option.SortOrder = sortOrder;
        option.IsCorrect = isCorrect;
        return await AssessmentQuestionOption.UpdateAsync(connectionFactory, option, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Marks one option as the single correct option for its question.
    /// Other options are cleared first to respect the filtered unique index.
    /// </summary>
    public async Task<bool> SetCorrectOptionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        long assessmentQuestionOptionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        await GetMultipleChoiceQuestionAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken);

        List<AssessmentQuestionOption> options = (await AssessmentQuestionOption.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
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
            await AssessmentQuestionOption.UpdateAsync(connectionFactory, option, cancellationToken: cancellationToken);
        }

        if (!target.IsCorrect)
        {
            target.IsCorrect = true;
            return await AssessmentQuestionOption.UpdateAsync(connectionFactory, target, cancellationToken: cancellationToken);
        }

        return true;
    }

    public async Task<bool> DeleteOptionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionOptionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        AssessmentQuestionOption? option =
            await AssessmentQuestionOption.GetByIdAsync(connectionFactory, assessmentQuestionOptionId, cancellationToken: cancellationToken);
        if (option is null)
        {
            return false;
        }

        bool selectedByStudent = (await StudentAnswer.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Any(answer => answer.SelectedOptionId == assessmentQuestionOptionId);
        if (selectedByStudent)
        {
            throw new InvalidOperationException(
                "An option selected by a student answer cannot be deleted.");
        }

        return await AssessmentQuestionOption.DeleteAsync(connectionFactory, assessmentQuestionOptionId, cancellationToken: cancellationToken);
    }

    public async Task<long> AddImageAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        byte[] imageData,
        string imageContentType,
        string originalFileName,
        int sortOrder,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (await AssessmentQuestion.GetByIdAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken) is null)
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

        bool orderUsed = (await AssessmentQuestionImage.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).Any(image =>
            image.AssessmentQuestionId == assessmentQuestionId && image.SortOrder == sortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another image for this question already uses that SortOrder.");
        }

        return await AssessmentQuestionImage.InsertAsync(
            connectionFactory,
            new AssessmentQuestionImage
            {
                AssessmentQuestionId = assessmentQuestionId,
                ImageData = imageData,
                ImageContentType = imageContentType.Trim(),
                OriginalFileName = originalFileName.Trim(),
                SortOrder = sortOrder
            }, cancellationToken: cancellationToken);
    }

    public async Task<bool> DeleteImageAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionImageId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await AssessmentQuestionImage.DeleteAsync(connectionFactory, assessmentQuestionImageId, cancellationToken: cancellationToken);
    }

    public async Task<List<AssessmentQuestion>> GetQuestionsAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await AssessmentQuestion.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(question => question.AssessmentId == assessmentId)
            .OrderBy(question => question.SortOrder)
            .ToList();
    }

    public async Task<List<AssessmentQuestionOption>> GetOptionsAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await AssessmentQuestionOption.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(option => option.AssessmentQuestionId == assessmentQuestionId)
            .OrderBy(option => option.SortOrder)
            .ToList();
    }

    public async Task<List<AssessmentQuestionImage>> GetImagesAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await AssessmentQuestionImage.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(image => image.AssessmentQuestionId == assessmentQuestionId)
            .OrderBy(image => image.SortOrder)
            .ToList();
    }

    private static async Task<AssessmentQuestion> GetMultipleChoiceQuestionAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        AssessmentQuestion? question = await AssessmentQuestion.GetByIdAsync(connectionFactory, assessmentQuestionId, cancellationToken: cancellationToken);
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

    private static async Task ValidateOptionOrderAndCorrectnessAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        int sortOrder,
        bool isCorrect,
        long? existingOptionId,
        CancellationToken cancellationToken = default)
    {
        if (sortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder), "Sort order cannot be negative.");
        }

        List<AssessmentQuestionOption> existingOptions = (await AssessmentQuestionOption.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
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
