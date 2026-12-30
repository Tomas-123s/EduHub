using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages courses, their target StudyYears, publishing, and soft deletion.
/// </summary>
public class CourseService
{
    public async Task<bool> UpdateImageAsync(DatabaseConnectionFactory connectionFactory, long courseId, byte[] imageData, string imageContentType, string originalFileName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ProcessedReceiptImage processed = ReceiptImageProcessor.Process(imageData, imageContentType, originalFileName);
        return await Course.UpdateImageAsync(connectionFactory, courseId, processed.ImageData, processed.ImageContentType, cancellationToken);
    }

    public Task<(byte[] Data, string ContentType)?> GetImageAsync(DatabaseConnectionFactory connectionFactory, long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Course.GetImageAsync(connectionFactory, courseId, cancellationToken);
    }

    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string title,
        string? description,
        decimal originalPrice,
        IEnumerable<byte> studyYearIds,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(studyYearIds);

        string cleanTitle = ValidateTitle(title);
        InputValidator.RequireNonNegative(originalPrice, nameof(originalPrice));

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status == "Deleted")
        {
            throw new InvalidOperationException("The TeacherSpace does not exist or is deleted.");
        }

        TeacherTeachingProfile teacherProfile = await GetConfiguredTeacherProfileAsync(connectionFactory, space.OwnerPersonId, cancellationToken);

        List<byte> targets = studyYearIds.Distinct().OrderBy(id => id).ToList();
        if (targets.Count == 0)
        {
            throw new ArgumentException("A course must target at least one StudyYear.", nameof(studyYearIds));
        }

        foreach (byte studyYearId in targets)
        {
            if (studyYearId < 1 || studyYearId > 12 ||
                await StudyYear.GetByIdAsync(connectionFactory, studyYearId, cancellationToken: cancellationToken) is not StudyYear studyYear)
            {
                throw new ArgumentException("A target StudyYear does not exist.", nameof(studyYearIds));
            }
            if (!teacherProfile.Stages.Contains(studyYear.Stage, StringComparer.Ordinal))
                throw new ArgumentException("A course can target only grades from the teacher's selected teaching stages.", nameof(studyYearIds));
        }

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        long courseId = await Course.InsertAsync(
            transaction,
            new Course
            {
                TeacherSpaceId = teacherSpaceId,
                Title = cleanTitle,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                OriginalPrice = originalPrice,
                IsPublished = false,
                IsDeleted = false
            }, cancellationToken: cancellationToken);

        foreach (byte studyYearId in targets)
        {
            await CourseStudyYear.InsertAsync(
                transaction,
                new CourseStudyYear { CourseId = courseId, StudyYearId = studyYearId }, cancellationToken: cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return courseId;
    }

    public async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        string title,
        string? description,
        decimal originalPrice,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanTitle = ValidateTitle(title);
        InputValidator.RequireNonNegative(originalPrice, nameof(originalPrice));

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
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
        return await Course.UpdateAsync(connectionFactory, course, cancellationToken: cancellationToken);
    }

    public async Task<bool> SetPublishedAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        bool isPublished,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (course is null)
        {
            return false;
        }

        if (course.IsDeleted)
        {
            throw new InvalidOperationException("A deleted course cannot be published.");
        }

        course.IsPublished = isPublished;
        return await Course.UpdateAsync(connectionFactory, course, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Marks the course deleted without removing historical records.
    /// </summary>
    public async Task<bool> SoftDeleteAsync(DatabaseConnectionFactory connectionFactory, long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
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
        return await Course.UpdateAsync(connectionFactory, course, cancellationToken: cancellationToken);
    }

    public async Task<List<byte>> GetStudyYearIdsAsync(DatabaseConnectionFactory connectionFactory, long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await CourseStudyYear.GetByCourseIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken))
            .Select(item => item.StudyYearId)
            .OrderBy(id => id)
            .ToList();
    }

    public async Task<bool> AddStudyYearAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        byte studyYearId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Course? course = await Course.GetByIdAsync(connectionFactory, courseId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted)
        {
            throw new InvalidOperationException("The course does not exist or is deleted.");
        }

        if (studyYearId < 1 || studyYearId > 12 ||
            await StudyYear.GetByIdAsync(connectionFactory, studyYearId, cancellationToken: cancellationToken) is null)
        {
            throw new ArgumentException("The StudyYear does not exist.", nameof(studyYearId));
        }

        TeacherSpace? courseSpace = await TeacherSpace.GetByIdAsync(connectionFactory, course.TeacherSpaceId, cancellationToken: cancellationToken);
        if (courseSpace is null) throw new InvalidOperationException("The course TeacherSpace was not found.");
        TeacherTeachingProfile teacherProfile = await GetConfiguredTeacherProfileAsync(connectionFactory, courseSpace.OwnerPersonId, cancellationToken);
        StudyYear selectedStudyYear = (await StudyYear.GetByIdAsync(connectionFactory, studyYearId, cancellationToken: cancellationToken))!;
        if (!teacherProfile.Stages.Contains(selectedStudyYear.Stage, StringComparer.Ordinal))
            throw new ArgumentException("A course can target only grades from the teacher's selected teaching stages.", nameof(studyYearId));

        if (await CourseStudyYear.GetByIdAsync(connectionFactory, courseId, studyYearId, cancellationToken: cancellationToken) is not null)
        {
            throw new InvalidOperationException("The course already targets this StudyYear.");
        }

        try
        {
            return await CourseStudyYear.InsertAsync(
                connectionFactory,
                new CourseStudyYear { CourseId = courseId, StudyYearId = studyYearId }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("The course already targets this StudyYear.", exception);
        }
    }

    private static async Task<TeacherTeachingProfile> GetConfiguredTeacherProfileAsync(DatabaseConnectionFactory connectionFactory, long personId, CancellationToken cancellationToken)
    {
        TeacherTeachingProfile? profile = await TeacherTeachingProfile.GetAsync(connectionFactory, personId, cancellationToken);
        if (profile is null || !profile.IsConfigured)
            throw new InvalidOperationException("Set the teacher's subject and teaching stages before creating or changing course targets.");
        return profile;
    }

    public async Task<bool> RemoveStudyYearAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        byte studyYearId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if ((await GetStudyYearIdsAsync(connectionFactory, courseId, cancellationToken: cancellationToken)).Count <= 1)
        {
            throw new InvalidOperationException("A course must keep at least one target StudyYear.");
        }

        return await CourseStudyYear.DeleteAsync(connectionFactory, courseId, studyYearId, cancellationToken: cancellationToken);
    }

    public async Task<List<Course>> GetBySpaceAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Course.GetByTeacherSpaceIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Returns one page of non-deleted courses in a TeacherSpace.
    /// </summary>
    public async Task<PagedResult<Course>> GetPageBySpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        bool publishedOnly,
        int pageNumber,
        int pageSize,
        byte? studyYearId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        (int offset, int validatedPageSize) = InputValidator.ValidatePage(pageNumber, pageSize);
        (List<Course> items, int totalCount) = await Course.GetPageByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            publishedOnly,
            offset,
            validatedPageSize,
            studyYearId,
            cancellationToken);

        return new PagedResult<Course>(items, pageNumber, validatedPageSize, totalCount);
    }

    private static string ValidateTitle(string? title)
    {
        return InputValidator.RequireText(title, nameof(title), 200);
    }
}
