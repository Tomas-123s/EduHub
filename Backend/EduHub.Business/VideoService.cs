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

    private readonly PlatformFeeService _platformFeeService;

    public VideoService(PlatformFeeService platformFeeService)
    {
        ArgumentNullException.ThrowIfNull(platformFeeService);
        _platformFeeService = platformFeeService;
    }

    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        long lessonId,
        string title,
        string? providerVideoId = null,
        decimal? providerStorageGB = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (await Lesson.GetByIdAsync(connectionFactory, lessonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The lesson does not exist.");
        }

        if (providerStorageGB is < 0)
        {
            throw new ArgumentException("Video storage size cannot be negative.", nameof(providerStorageGB));
        }

        string cleanTitle = title?.Trim() ?? string.Empty;
        if (cleanTitle.Length == 0 || cleanTitle.Length > 200)
        {
            throw new ArgumentException("Video title is required and must be 200 characters or fewer.", nameof(title));
        }

        string? cleanProviderId = NormalizeProviderVideoId(providerVideoId);

        return await Video.InsertAsync(
            connectionFactory,
            new Video
            {
                LessonId = lessonId,
                ProviderVideoId = cleanProviderId,
                Title = cleanTitle,
                ProcessingStatus = "Pending",
                ProviderStorageGB = providerStorageGB
            }, cancellationToken: cancellationToken);
    }

    public async Task<bool> SetProviderVideoIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        string providerVideoId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = await Video.GetByIdAsync(connectionFactory, videoId, cancellationToken: cancellationToken);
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
        return await Video.UpdateAsync(connectionFactory, video, cancellationToken: cancellationToken);
    }

    public async Task<bool> UpdateProcessingStatusAsync(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        string processingStatus,
        decimal? providerStorageGB = null,
        CancellationToken cancellationToken = default)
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

        Video? video = await Video.GetByIdAsync(connectionFactory, videoId, cancellationToken: cancellationToken);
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

        if (processingStatus != "Ready")
        {
            return await Video.UpdateAsync(connectionFactory, video, cancellationToken: cancellationToken);
        }

        PlatformFeeSettings settings = await _platformFeeService.GetSettingsAsync(
            connectionFactory,
            cancellationToken) ?? throw new InvalidOperationException("Platform fee settings are not initialized.");
        decimal videoFee = settings.VideoUploadFee
            ?? throw new InvalidOperationException("The video upload fee has not been configured.");

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        Video? currentVideo = await Video.GetByIdAsync(transaction, videoId, cancellationToken: cancellationToken);
        if (currentVideo is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        currentVideo.ProcessingStatus = processingStatus;
        if (providerStorageGB is not null)
        {
            currentVideo.ProviderStorageGB = providerStorageGB;
        }

        await Video.UpdateAsync(transaction, currentVideo, cancellationToken: cancellationToken);
        await VideoUsageFee.CreateForVideoAsync(transaction, videoId, videoFee, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<bool> RequestDeletionAsync(DatabaseConnectionFactory connectionFactory, long videoId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = await Video.GetByIdAsync(connectionFactory, videoId, cancellationToken: cancellationToken);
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
        return await Video.UpdateAsync(connectionFactory, video, cancellationToken: cancellationToken);
    }

    public async Task<bool> RecordDeleteFailureAsync(
        DatabaseConnectionFactory connectionFactory,
        long videoId,
        string errorMessage,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = await Video.GetByIdAsync(connectionFactory, videoId, cancellationToken: cancellationToken);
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
        return await Video.UpdateAsync(connectionFactory, video, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Marks a video deleted only after the provider confirms deletion.
    /// </summary>
    public async Task<bool> ConfirmDeletedAsync(DatabaseConnectionFactory connectionFactory, long videoId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        Video? video = await Video.GetByIdAsync(connectionFactory, videoId, cancellationToken: cancellationToken);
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
        return await Video.UpdateAsync(connectionFactory, video, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Checks all playback conditions for a student: Ready video, published course/lesson,
    /// Active TeacherSpace membership, Active enrollment, and available content.
    /// </summary>
    public async Task<bool> CanPlayVideoAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        long videoId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        DateTime checkTime = (atUtc ?? DateTime.UtcNow).ToUniversalTime();

        Video? video = await Video.GetByIdAsync(connectionFactory, videoId, cancellationToken: cancellationToken);
        if (video is null || video.ProcessingStatus != "Ready" || video.DeletedAt is not null)
        {
            return false;
        }

        Lesson? lesson = await Lesson.GetByIdAsync(connectionFactory, video.LessonId, cancellationToken: cancellationToken);
        if (lesson is null || !lesson.IsPublished ||
            (lesson.AvailableAt is not null && lesson.AvailableAt > checkTime))
        {
            return false;
        }

        CourseSection? section = await CourseSection.GetByIdAsync(connectionFactory, lesson.CourseSectionId, cancellationToken: cancellationToken);
        if (section is null)
        {
            return false;
        }

        Course? course = await Course.GetByIdAsync(connectionFactory, section.CourseId, cancellationToken: cancellationToken);
        if (course is null || course.IsDeleted || !course.IsPublished)
        {
            return false;
        }

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, course.TeacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status != "Active")
        {
            return false;
        }

        if (await StudentProfile.GetByIdAsync(connectionFactory, studentPersonId, cancellationToken: cancellationToken) is null)
        {
            return false;
        }

        SpaceMember? membership = (await SpaceMember.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).FirstOrDefault(member =>
            member.TeacherSpaceId == course.TeacherSpaceId &&
            member.PersonId == studentPersonId &&
            member.Status == "Active");
        if (membership is null)
        {
            return false;
        }

        // Active enrollment is granted only after a confirmed payment.
        return (await CourseEnrollment.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).Any(enrollment =>
            enrollment.CourseId == course.CourseId &&
            enrollment.SpaceMemberId == membership.SpaceMemberId &&
            enrollment.Status == "Active" &&
            enrollment.EndedAt is null);
    }

    /// <summary>
    /// Validates student access and consumes one of the student's three video starts.
    /// A null result means the student has already used all starts.
    /// </summary>
    public async Task<int?> StartVideoAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        long videoId,
        CancellationToken cancellationToken = default)
    {
        bool allowed = await CanPlayVideoAsync(
            connectionFactory, studentPersonId, videoId, DateTime.UtcNow, cancellationToken);
        if (!allowed)
        {
            throw new UnauthorizedAccessException("لا تملك صلاحية مشاهدة هذا الفيديو.");
        }

        return await VideoPlaybackAttempt.TryRecordStartAsync(
            connectionFactory, videoId, studentPersonId, cancellationToken);
    }

    public async Task<List<Video>> GetByLessonAsync(DatabaseConnectionFactory connectionFactory, long lessonId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await Video.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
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
