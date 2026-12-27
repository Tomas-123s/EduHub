using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages video metadata, provider processing/deletion states, and playback authorization.
/// Video bytes are never stored here.
/// </summary>
public class VideoService
{
    private static readonly string[] ProcessingStatuses = { "Pending", "Processing", "Ready", "Failed" };

    public long Create(
        DatabaseConnectionFactory connectionFactory,
        long lessonId,
        string title,
        string? providerVideoId = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (Lesson.GetById(connectionFactory, lessonId) is null)
        {
            throw new InvalidOperationException("The lesson does not exist.");
        }

        string cleanTitle = title?.Trim() ?? string.Empty;
        if (cleanTitle.Length == 0 || cleanTitle.Length > 200)
        {
            throw new ArgumentException("Video title is required and must be 200 characters or fewer.", nameof(title));
        }

        string? cleanProviderId = NormalizeProviderVideoId(providerVideoId);

        return Video.Insert(
            connectionFactory,
            new Video
            {
                LessonId = lessonId,
                ProviderVideoId = cleanProviderId,
                Title = cleanTitle,
                ProcessingStatus = "Pending"
            });
    }

    public bool SetProviderVideoId(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        string providerVideoId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = Video.GetById(connectionFactory, videoId);
        if (video is null)
        {
            return false;
        }

        if (video.ProcessingStatus == "DeletePending" || video.ProcessingStatus == "Deleted")
        {
            throw new InvalidOperationException("A video marked for deletion cannot receive a provider ID.");
        }

        string? cleanProviderId = NormalizeProviderVideoId(providerVideoId);
        if (cleanProviderId is null)
        {
            throw new ArgumentException("Provider video ID is required.", nameof(providerVideoId));
        }

        video.ProviderVideoId = cleanProviderId;
        return Video.Update(connectionFactory, video);
    }

    public bool UpdateProcessingStatus(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        string processingStatus,
        decimal? providerStorageGB = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!ProcessingStatuses.Contains(processingStatus))
        {
            throw new ArgumentException("Invalid video processing status.", nameof(processingStatus));
        }

        if (providerStorageGB is < 0)
        {
            throw new ArgumentException("Provider storage cannot be negative.", nameof(providerStorageGB));
        }

        Video? video = Video.GetById(connectionFactory, videoId);
        if (video is null)
        {
            return false;
        }

        if (video.ProcessingStatus == "DeletePending" || video.ProcessingStatus == "Deleted")
        {
            throw new InvalidOperationException("A deleting or deleted video cannot change processing status.");
        }

        if (processingStatus == "Ready" && string.IsNullOrWhiteSpace(video.ProviderVideoId))
        {
            throw new InvalidOperationException("A video cannot become Ready without a provider video ID.");
        }

        video.ProcessingStatus = processingStatus;
        if (providerStorageGB is not null)
        {
            video.ProviderStorageGB = providerStorageGB;
        }

        return Video.Update(connectionFactory, video);
    }

    public bool RequestDeletion(DatabaseConnectionFactory connectionFactory, long videoId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = Video.GetById(connectionFactory, videoId);
        if (video is null)
        {
            return false;
        }

        if (video.ProcessingStatus == "Deleted")
        {
            throw new InvalidOperationException("The video is already deleted.");
        }

        if (video.ProcessingStatus == "DeletePending")
        {
            return true;
        }

        video.ProcessingStatus = "DeletePending";
        video.DeleteRequestedAt = DateTime.UtcNow;
        return Video.Update(connectionFactory, video);
    }

    public bool RecordDeleteFailure(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        string errorMessage)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = Video.GetById(connectionFactory, videoId);
        if (video is null)
        {
            return false;
        }

        if (video.ProcessingStatus != "DeletePending")
        {
            throw new InvalidOperationException("Deletion failures can only be recorded for DeletePending videos.");
        }

        if (string.IsNullOrWhiteSpace(errorMessage) || errorMessage.Length > 1000)
        {
            throw new ArgumentException("Error message is required and must be 1000 characters or fewer.", nameof(errorMessage));
        }

        video.DeleteAttemptCount += 1;
        video.LastDeleteAttemptAt = DateTime.UtcNow;
        video.LastDeleteError = errorMessage.Trim();
        return Video.Update(connectionFactory, video);
    }

    /// <summary>
    /// Marks a video deleted only after the provider confirms deletion.
    /// </summary>
    public bool ConfirmDeleted(DatabaseConnectionFactory connectionFactory, long videoId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = Video.GetById(connectionFactory, videoId);
        if (video is null)
        {
            return false;
        }

        if (video.ProcessingStatus != "DeletePending")
        {
            throw new InvalidOperationException("Only a DeletePending video can be confirmed deleted.");
        }

        video.DeleteAttemptCount += 1;
        video.LastDeleteAttemptAt = DateTime.UtcNow;
        video.ProcessingStatus = "Deleted";
        video.DeletedAt = DateTime.UtcNow;
        return Video.Update(connectionFactory, video);
    }

    /// <summary>
    /// Checks all playback conditions for a student: Ready video, published course/lesson,
    /// Active TeacherSpace membership, Active enrollment, and available content.
    /// </summary>
    public bool CanPlayVideo(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        long videoId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        DateTime checkTime = (atUtc ?? DateTime.UtcNow).ToUniversalTime();

        Video? video = Video.GetById(connectionFactory, videoId);
        if (video is null || video.ProcessingStatus != "Ready" || video.DeletedAt is not null)
        {
            return false;
        }

        Lesson? lesson = Lesson.GetById(connectionFactory, video.LessonId);
        if (lesson is null || !lesson.IsPublished ||
            (lesson.AvailableAt is not null && lesson.AvailableAt > checkTime))
        {
            return false;
        }

        CourseSection? section = CourseSection.GetById(connectionFactory, lesson.CourseSectionId);
        if (section is null)
        {
            return false;
        }

        Course? course = Course.GetById(connectionFactory, section.CourseId);
        if (course is null || course.IsDeleted || !course.IsPublished)
        {
            return false;
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, course.TeacherSpaceId);
        if (space is null || space.Status != "Active")
        {
            return false;
        }

        if (StudentProfile.GetById(connectionFactory, studentPersonId) is null)
        {
            return false;
        }

        SpaceMember? membership = SpaceMember.GetAll(connectionFactory).FirstOrDefault(member =>
            member.TeacherSpaceId == course.TeacherSpaceId &&
            member.PersonId == studentPersonId &&
            member.Status == "Active");
        if (membership is null)
        {
            return false;
        }

        // Active enrollment is granted only after a confirmed payment.
        return CourseEnrollment.GetAll(connectionFactory).Any(enrollment =>
            enrollment.CourseId == course.CourseId &&
            enrollment.SpaceMemberId == membership.SpaceMemberId &&
            enrollment.Status == "Active" &&
            enrollment.EndedAt is null);
    }

    public List<Video> GetByLesson(DatabaseConnectionFactory connectionFactory, long lessonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Video.GetAll(connectionFactory)
            .Where(video => video.LessonId == lessonId)
            .ToList();
    }

    private static string? NormalizeProviderVideoId(string? providerVideoId)
    {
        if (string.IsNullOrWhiteSpace(providerVideoId))
        {
            return null;
        }

        string clean = providerVideoId.Trim();
        if (clean.Length > 150)
        {
            throw new ArgumentException("Provider video ID must be 150 characters or fewer.", nameof(providerVideoId));
        }

        return clean;
    }
}
