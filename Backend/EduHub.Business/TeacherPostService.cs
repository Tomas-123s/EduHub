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
    public long CreatePost(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long createdByPersonId,
        string content,
        string audience)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        if (space is null || space.Status == "Deleted")
        {
            throw new InvalidOperationException("The TeacherSpace does not exist or is deleted.");
        }

        if (!_authorizationService.IsSpaceOwner(connectionFactory, teacherSpaceId, createdByPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can create posts.");
        }

        string cleanContent = ValidateContent(content);
        string cleanAudience = ValidateAudience(audience);

        return TeacherPost.Insert(
            connectionFactory,
            new TeacherPost
            {
                TeacherSpaceId = teacherSpaceId,
                CreatedByPersonId = createdByPersonId,
                Content = cleanContent,
                Audience = cleanAudience
            });
    }

    public bool UpdatePost(
        DatabaseConnectionFactory connectionFactory,
        long teacherPostId,
        string content,
        string audience,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPost? post = TeacherPost.GetById(connectionFactory, teacherPostId);
        if (post is null)
        {
            return false;
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, post.TeacherSpaceId);
        if (space is null || space.Status == "Deleted")
        {
            throw new InvalidOperationException("The post's TeacherSpace is deleted.");
        }

        if (!_authorizationService.IsSpaceOwner(connectionFactory, post.TeacherSpaceId, actorPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can edit posts.");
        }

        post.Content = ValidateContent(content);
        post.Audience = ValidateAudience(audience);
        return TeacherPost.Update(connectionFactory, post);
    }

    public bool DeletePost(
        DatabaseConnectionFactory connectionFactory,
        long teacherPostId,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherPost? post = TeacherPost.GetById(connectionFactory, teacherPostId);
        if (post is null)
        {
            return false;
        }

        if (!_authorizationService.IsSpaceOwner(connectionFactory, post.TeacherSpaceId, actorPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can delete posts.");
        }

        return TeacherPost.Delete(connectionFactory, teacherPostId);
    }

    /// <summary>
    /// Returns the posts visible to one student based on Active membership, Active paid
    /// enrollments in the space's courses, and the post audience.
    /// </summary>
    public List<TeacherPost> GetVisiblePostsForStudent(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long studentPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        if (space is null || space.Status != "Active")
        {
            return new List<TeacherPost>();
        }

        if (StudentProfile.GetById(connectionFactory, studentPersonId) is null)
        {
            return new List<TeacherPost>();
        }

        SpaceMember? membership = SpaceMember.GetAll(connectionFactory).FirstOrDefault(member =>
            member.TeacherSpaceId == teacherSpaceId &&
            member.PersonId == studentPersonId &&
            member.Status == "Active");
        if (membership is null)
        {
            return new List<TeacherPost>();
        }

        HashSet<long> courseIds = Course.GetAll(connectionFactory)
            .Where(course => course.TeacherSpaceId == teacherSpaceId && !course.IsDeleted)
            .Select(course => course.CourseId)
            .ToHashSet();

        List<CourseEnrollment> activeEnrollments = CourseEnrollment.GetAll(connectionFactory)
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

        return TeacherPost.GetAll(connectionFactory)
            .Where(post =>
                post.TeacherSpaceId == teacherSpaceId &&
                allowedAudiences.Contains(post.Audience))
            .OrderByDescending(post => post.CreatedAt)
            .ToList();
    }

    /// <summary>
    /// Returns all posts in a space for management by its owner.
    /// </summary>
    public List<TeacherPost> GetPostsForOwner(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long ownerPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!_authorizationService.IsSpaceOwner(connectionFactory, teacherSpaceId, ownerPersonId))
        {
            throw new UnauthorizedAccessException("Only the TeacherSpace owner can view all posts.");
        }

        return TeacherPost.GetAll(connectionFactory)
            .Where(post => post.TeacherSpaceId == teacherSpaceId)
            .OrderByDescending(post => post.CreatedAt)
            .ToList();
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
