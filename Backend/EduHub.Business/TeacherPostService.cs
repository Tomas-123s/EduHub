using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages text-only TeacherSpace posts and enforces backend audience visibility.
/// OnlineOnly and OfflineOnly visibility require an Active enrollment of that mode
/// in a course belonging to the TeacherSpace. Both is visible to every Active student member.
/// </summary>
public class TeacherPostService
{
    private static readonly string[] AllowedAudiences = { "OnlineOnly", "OfflineOnly", "Both" };

    private readonly AuthorizationService _authorizationService;

    public TeacherPostService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Creates a post as the TeacherSpace owner.
    /// </summary>
    public async Task<long> CreatePostAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long createdByPersonId,
        string content,
        string audience,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status == "Deleted")
        {
            throw new InvalidOperationException("The TeacherSpace does not exist or is deleted.");
        }

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, createdByPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can create posts.");
        }

        string cleanContent = ValidateContent(content);
        string cleanAudience = ValidateAudience(audience);

        return await TeacherPost.InsertAsync(
            connectionFactory,
            new TeacherPost
            {
                TeacherSpaceId = teacherSpaceId,
                CreatedByPersonId = createdByPersonId,
                Content = cleanContent,
                Audience = cleanAudience
            }, cancellationToken: cancellationToken);
    }

    public async Task<bool> UpdatePostAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPostId,
        string content,
        string audience,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPost? post = await TeacherPost.GetByIdAsync(connectionFactory, teacherPostId, cancellationToken: cancellationToken);
        if (post is null)
        {
            return false;
        }

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, post.TeacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status == "Deleted")
        {
            throw new InvalidOperationException("The post's TeacherSpace is deleted.");
        }

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, post.TeacherSpaceId, actorPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can edit posts.");
        }

        post.Content = ValidateContent(content);
        post.Audience = ValidateAudience(audience);
        return await TeacherPost.UpdateAsync(connectionFactory, post, cancellationToken: cancellationToken);
    }

    public async Task<bool> DeletePostAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPostId,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPost? post = await TeacherPost.GetByIdAsync(connectionFactory, teacherPostId, cancellationToken: cancellationToken);
        if (post is null)
        {
            return false;
        }

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, post.TeacherSpaceId, actorPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can delete posts.");
        }

        return await TeacherPost.DeleteAsync(connectionFactory, teacherPostId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Returns the posts visible to one student based on Active membership, Active paid
    /// enrollments in the space's courses, and the post audience.
    /// </summary>
    public async Task<List<TeacherPost>> GetVisiblePostsForStudentAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status != "Active")
        {
            return new List<TeacherPost>();
        }

        if (await StudentProfile.GetByIdAsync(connectionFactory, studentPersonId, cancellationToken: cancellationToken) is null)
        {
            return new List<TeacherPost>();
        }

        SpaceMember? membership = (await SpaceMember.GetAllAsync(connectionFactory, cancellationToken: cancellationToken)).FirstOrDefault(member =>
            member.TeacherSpaceId == teacherSpaceId &&
            member.PersonId == studentPersonId &&
            member.Status == "Active");
        if (membership is null)
        {
            return new List<TeacherPost>();
        }

        HashSet<long> courseIds = (await Course.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(course => course.TeacherSpaceId == teacherSpaceId && !course.IsDeleted)
            .Select(course => course.CourseId)
            .ToHashSet();

        List<CourseEnrollment> activeEnrollments = (await CourseEnrollment.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(enrollment =>
                enrollment.SpaceMemberId == membership.SpaceMemberId &&
                enrollment.Status == "Active" &&
                enrollment.EndedAt is null &&
                courseIds.Contains(enrollment.CourseId))
            .ToList();

        HashSet<string> allowedAudiences = new HashSet<string> { "Both" };
        if (activeEnrollments.Any(enrollment => enrollment.Mode == "Online"))
        {
            allowedAudiences.Add("OnlineOnly");
        }

        if (activeEnrollments.Any(enrollment => enrollment.Mode == "Offline"))
        {
            allowedAudiences.Add("OfflineOnly");
        }

        return (await TeacherPost.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(post =>
                post.TeacherSpaceId == teacherSpaceId &&
                allowedAudiences.Contains(post.Audience))
            .OrderByDescending(post => post.CreatedAt)
            .ToList();
    }

    /// <summary>
    /// Returns all posts in a space for management by its owner.
    /// </summary>
    public async Task<List<TeacherPost>> GetPostsForOwnerAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long ownerPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, ownerPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can view all posts.");
        }

        return (await TeacherPost.GetAllAsync(connectionFactory, cancellationToken: cancellationToken))
            .Where(post => post.TeacherSpaceId == teacherSpaceId)
            .OrderByDescending(post => post.CreatedAt)
            .ToList();
    }

    /// <summary>
    /// Returns one page of posts in a TeacherSpace for management by its owner.
    /// </summary>
    public async Task<PagedResult<TeacherPost>> GetPageForOwnerAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long ownerPersonId,
        int pageNumber,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, ownerPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can view all posts.");
        }

        (int offset, int validatedPageSize) = InputValidator.ValidatePage(pageNumber, pageSize);
        (List<TeacherPost> items, int totalCount) = await TeacherPost.GetPageByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            offset,
            validatedPageSize,
            cancellationToken);

        return new PagedResult<TeacherPost>(items, pageNumber, validatedPageSize, totalCount);
    }

    private static string ValidateContent(string? content)
    {
        string clean = content?.Trim() ?? string.Empty;
        if (clean.Length == 0)
        {
            throw new ArgumentException("Post content is required.", nameof(content));
        }

        return clean;
    }

    private static string ValidateAudience(string? audience)
    {
        string clean = audience?.Trim() ?? string.Empty;
        if (!AllowedAudiences.Contains(clean))
        {
            throw new ArgumentException(
                "Post audience must be OnlineOnly, OfflineOnly, or Both.",
                nameof(audience));
        }

        return clean;
    }
}
