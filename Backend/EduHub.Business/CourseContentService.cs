using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages course sections and lessons, including ordering, publication, and availability.
/// </summary>
public class CourseContentService
{
    public long AddSection(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string title,
        string? description,
        int sortOrder)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        string cleanTitle = ValidateTitle(title, "Section");
        if (sortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder), "Sort order cannot be negative.");
        }

        bool orderUsed = CourseSection.GetAll(connectionFactory).Any(section =>
            section.CourseId == courseId && section.SortOrder == sortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another section in this course already uses that SortOrder.");
        }

        return CourseSection.Insert(
            connectionFactory,
            new CourseSection
            {
                CourseId = courseId,
                Title = cleanTitle,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                SortOrder = sortOrder
            });
    }

    public bool UpdateSection(
        DatabaseConnectionFactory connectionFactory,
        CourseSection section)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(section);

        string cleanTitle = ValidateTitle(section.Title, "Section");
        if (section.SortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(section), "Sort order cannot be negative.");
        }

        bool orderUsed = CourseSection.GetAll(connectionFactory).Any(item =>
            item.CourseId == section.CourseId &&
            item.CourseSectionId != section.CourseSectionId &&
            item.SortOrder == section.SortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another section in this course already uses that SortOrder.");
        }

        section.Title = cleanTitle;
        section.Description = string.IsNullOrWhiteSpace(section.Description) ? null : section.Description.Trim();
        return CourseSection.Update(connectionFactory, section);
    }

    public long AddLesson(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        string title,
        string? description,
        int sortOrder,
        bool isPublished = false,
        DateTime? availableAt = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (CourseSection.GetById(connectionFactory, courseSectionId) is null)
        {
            throw new InvalidOperationException("The course section does not exist.");
        }

        string cleanTitle = ValidateTitle(title, "Lesson");
        if (sortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(sortOrder), "Sort order cannot be negative.");
        }

        bool orderUsed = Lesson.GetAll(connectionFactory).Any(lesson =>
            lesson.CourseSectionId == courseSectionId && lesson.SortOrder == sortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another lesson in this section already uses that SortOrder.");
        }

        return Lesson.Insert(
            connectionFactory,
            new Lesson
            {
                CourseSectionId = courseSectionId,
                Title = cleanTitle,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                SortOrder = sortOrder,
                IsPublished = isPublished,
                AvailableAt = availableAt?.ToUniversalTime()
            });
    }

    public bool UpdateLesson(
        DatabaseConnectionFactory connectionFactory,
        Lesson lesson)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(lesson);

        string cleanTitle = ValidateTitle(lesson.Title, "Lesson");
        if (lesson.SortOrder < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(lesson), "Sort order cannot be negative.");
        }

        bool orderUsed = Lesson.GetAll(connectionFactory).Any(item =>
            item.CourseSectionId == lesson.CourseSectionId &&
            item.LessonId != lesson.LessonId &&
            item.SortOrder == lesson.SortOrder);
        if (orderUsed)
        {
            throw new InvalidOperationException("Another lesson in this section already uses that SortOrder.");
        }

        lesson.Title = cleanTitle;
        lesson.Description = string.IsNullOrWhiteSpace(lesson.Description) ? null : lesson.Description.Trim();
        if (lesson.AvailableAt is not null)
        {
            lesson.AvailableAt = lesson.AvailableAt.Value.ToUniversalTime();
        }

        return Lesson.Update(connectionFactory, lesson);
    }

    public bool SetLessonPublished(
        DatabaseConnectionFactory connectionFactory,
        long lessonId,
        bool isPublished)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Lesson? lesson = Lesson.GetById(connectionFactory, lessonId);
        if (lesson is null)
        {
            return false;
        }

        lesson.IsPublished = isPublished;
        return Lesson.Update(connectionFactory, lesson);
    }

    public List<CourseSection> GetSections(DatabaseConnectionFactory connectionFactory, long courseId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return CourseSection.GetAll(connectionFactory)
            .Where(section => section.CourseId == courseId)
            .OrderBy(section => section.SortOrder)
            .ToList();
    }

    public List<Lesson> GetLessons(DatabaseConnectionFactory connectionFactory, long courseSectionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Lesson.GetAll(connectionFactory)
            .Where(lesson => lesson.CourseSectionId == courseSectionId)
            .OrderBy(lesson => lesson.SortOrder)
            .ToList();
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
