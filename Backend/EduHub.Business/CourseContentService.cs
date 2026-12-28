using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages course sections and lessons, including ordering, publication, and availability.
/// </summary>
public class CourseContentService
{
    public async Task<long> AddSectionAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string title,
        string? description,
        int sortOrder,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        string cleanTitle = ValidateTitle(title, "Section");
        InputValidator.RequireRange(sortOrder, nameof(sortOrder), 0, int.MaxValue);

        bool orderUsed = await CourseSection.OrderUsedAsync(
            connectionFactory,
            courseId,
            sortOrder,
            null,
            cancellationToken);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another section in this course already uses that SortOrder.");
        }

        try
        {
            return await CourseSection.InsertAsync(
                connectionFactory,
                new CourseSection
                {
                    CourseId = courseId,
                    Title = cleanTitle,
                    Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                    SortOrder = sortOrder
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "Another section in this course already uses that SortOrder.",
                exception);
        }
    }

    public async Task<bool> UpdateSectionAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        string title,
        string? description,
        int sortOrder,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanTitle = ValidateTitle(title, "Section");
        InputValidator.RequireRange(sortOrder, nameof(sortOrder), 0, int.MaxValue);

        CourseSection? section = await CourseSection.GetByIdAsync(connectionFactory, courseSectionId, cancellationToken: cancellationToken);
        if (section is null)
        {
            return false;
        }

        bool orderUsed = await CourseSection.OrderUsedAsync(
            connectionFactory,
            section.CourseId,
            sortOrder,
            section.CourseSectionId,
            cancellationToken);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another section in this course already uses that SortOrder.");
        }

        section.Title = cleanTitle;
        section.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        section.SortOrder = sortOrder;
        try
        {
            return await CourseSection.UpdateAsync(connectionFactory, section, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "Another section in this course already uses that SortOrder.",
                exception);
        }
    }

    public async Task<long> AddLessonAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        string title,
        string? description,
        int sortOrder,
        bool isPublished = false,
        DateTime? availableAt = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (await CourseSection.GetByIdAsync(connectionFactory, courseSectionId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The course section does not exist.");
        }

        string cleanTitle = ValidateTitle(title, "Lesson");
        InputValidator.RequireRange(sortOrder, nameof(sortOrder), 0, int.MaxValue);

        bool orderUsed = await Lesson.OrderUsedAsync(
            connectionFactory,
            courseSectionId,
            sortOrder,
            null,
            cancellationToken);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another lesson in this section already uses that SortOrder.");
        }

        try
        {
            return await Lesson.InsertAsync(
                connectionFactory,
                new Lesson
                {
                    CourseSectionId = courseSectionId,
                    Title = cleanTitle,
                    Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                    SortOrder = sortOrder,
                    IsPublished = isPublished,
                    AvailableAt = availableAt?.ToUniversalTime()
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "Another lesson in this section already uses that SortOrder.",
                exception);
        }
    }

    public async Task<bool> UpdateLessonAsync(
        DatabaseConnectionFactory connectionFactory,
        long lessonId,
        string title,
        string? description,
        int sortOrder,
        DateTime? availableAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanTitle = ValidateTitle(title, "Lesson");
        InputValidator.RequireRange(sortOrder, nameof(sortOrder), 0, int.MaxValue);

        Lesson? lesson = await Lesson.GetByIdAsync(connectionFactory, lessonId, cancellationToken: cancellationToken);
        if (lesson is null)
        {
            return false;
        }

        bool orderUsed = await Lesson.OrderUsedAsync(
            connectionFactory,
            lesson.CourseSectionId,
            sortOrder,
            lesson.LessonId,
            cancellationToken);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another lesson in this section already uses that SortOrder.");
        }

        lesson.Title = cleanTitle;
        lesson.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        lesson.SortOrder = sortOrder;
        lesson.AvailableAt = availableAt?.ToUniversalTime();
        try
        {
            return await Lesson.UpdateAsync(connectionFactory, lesson, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "Another lesson in this section already uses that SortOrder.",
                exception);
        }
    }

    public async Task<bool> SetLessonPublishedAsync(
        DatabaseConnectionFactory connectionFactory,
        long lessonId,
        bool isPublished,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Lesson? lesson = await Lesson.GetByIdAsync(connectionFactory, lessonId, cancellationToken: cancellationToken);
        if (lesson is null)
        {
            return false;
        }

        lesson.IsPublished = isPublished;
        return await Lesson.UpdateAsync(connectionFactory, lesson, cancellationToken: cancellationToken);
    }

    public async Task<List<CourseSection>> GetSectionsAsync(DatabaseConnectionFactory connectionFactory, long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await CourseSection.GetByCourseIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
    }

    public async Task<List<Lesson>> GetLessonsAsync(DatabaseConnectionFactory connectionFactory, long courseSectionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Lesson.GetByCourseSectionIdAsync(connectionFactory, courseSectionId, cancellationToken: cancellationToken);
    }

    private static string ValidateTitle(string? title, string entityName)
    {
        string clean = title?.Trim() ?? string.Empty;
        if (clean.Length == 0 || clean.Length > 200)
        {
            throw new ArgumentException($"{entityName} title is required and must be 200 characters or fewer.", nameof(title));
        }

        return clean;
    }
}
