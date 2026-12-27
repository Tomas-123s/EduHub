using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages courses, their target StudyYears, publishing, and soft deletion.
/// </summary>
public class CourseService
{
    public long Create(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string title,
        string? description,
        decimal originalPrice,
        IEnumerable<byte> studyYearIds)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(studyYearIds);

        string cleanTitle = ValidateTitle(title);
        if (originalPrice < 0)
        {
            throw new ArgumentException("Course original price cannot be negative.", nameof(originalPrice));
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        if (space is null || space.Status == "Deleted")
        {
            throw new InvalidOperationException("The TeacherSpace does not exist or is deleted.");
        }

        List<byte> targets = studyYearIds.Distinct().OrderBy(id => id).ToList();
        if (targets.Count == 0)
        {
            throw new ArgumentException("A course must target at least one StudyYear.", nameof(studyYearIds));
        }

        foreach (byte studyYearId in targets)
        {
            if (studyYearId < 1 || studyYearId > 12 ||
                StudyYear.GetById(connectionFactory, studyYearId) is null)
            {
                throw new ArgumentException("A target StudyYear does not exist.", nameof(studyYearIds));
            }
        }

        long courseId = Course.Insert(
            connectionFactory,
            new Course
            {
                TeacherSpaceId = teacherSpaceId,
                Title = cleanTitle,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                OriginalPrice = originalPrice,
                IsPublished = false,
                IsDeleted = false
            });

        foreach (byte studyYearId in targets)
        {
            CourseStudyYear.Insert(
                connectionFactory,
                new CourseStudyYear { CourseId = courseId, StudyYearId = studyYearId });
        }

        return courseId;
    }

    public bool Update(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string title,
        string? description,
        decimal originalPrice)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanTitle = ValidateTitle(title);
        if (originalPrice < 0)
        {
            throw new ArgumentException("Course original price cannot be negative.", nameof(originalPrice));
        }

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null)
        {
            return false;
        }

        if (course.IsDeleted)
        {
            throw new InvalidOperationException("A deleted course cannot be edited.");
        }

        course.Title = cleanTitle;
        course.Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim();
        course.OriginalPrice = originalPrice;
        return Course.Update(connectionFactory, course);
    }

    public bool SetPublished(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        bool isPublished)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null)
        {
            return false;
        }

        if (course.IsDeleted)
        {
            throw new InvalidOperationException("A deleted course cannot be published.");
        }

        course.IsPublished = isPublished;
        return Course.Update(connectionFactory, course);
    }

    /// <summary>
    /// Marks the course deleted without removing historical records.
    /// </summary>
    public bool SoftDelete(DatabaseConnectionFactory connectionFactory, long courseId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null)
        {
            return false;
        }

        if (course.IsDeleted)
        {
            return true;
        }

        course.IsPublished = false;
        course.IsDeleted = true;
        course.DeletedAt = DateTime.UtcNow;
        return Course.Update(connectionFactory, course);
    }

    public List<byte> GetStudyYearIds(DatabaseConnectionFactory connectionFactory, long courseId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return CourseStudyYear.GetAll(connectionFactory)
            .Where(item => item.CourseId == courseId)
            .Select(item => item.StudyYearId)
            .OrderBy(id => id)
            .ToList();
    }

    public bool AddStudyYear(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        byte studyYearId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = Course.GetById(connectionFactory, courseId);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        if (studyYearId < 1 || studyYearId > 12 ||
            StudyYear.GetById(connectionFactory, studyYearId) is null)
        {
            throw new ArgumentException("The StudyYear does not exist.", nameof(studyYearId));
        }

        if (CourseStudyYear.GetById(connectionFactory, courseId, studyYearId) is not null)
        {
            throw new InvalidOperationException("The course already targets this StudyYear.");
        }

        return CourseStudyYear.Insert(
            connectionFactory,
            new CourseStudyYear { CourseId = courseId, StudyYearId = studyYearId });
    }

    public bool RemoveStudyYear(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        byte studyYearId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (GetStudyYearIds(connectionFactory, courseId).Count <= 1)
        {
            throw new InvalidOperationException("A course must keep at least one target StudyYear.");
        }

        return CourseStudyYear.Delete(connectionFactory, courseId, studyYearId);
    }

    public List<Course> GetBySpace(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Course.GetAll(connectionFactory)
            .Where(course => course.TeacherSpaceId == teacherSpaceId)
            .ToList();
    }

    private static string ValidateTitle(string? title)
    {
        string clean = title?.Trim() ?? string.Empty;
        if (clean.Length == 0 || clean.Length > 200)
        {
            throw new ArgumentException("Course title is required and must be 200 characters or fewer.", nameof(title));
        }

        return clean;
    }
}
