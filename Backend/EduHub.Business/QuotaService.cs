using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Resolves plan limits and teacher overrides, calculates usage, and enforces quotas.
/// A null limit means unlimited. Inherit is different from Unlimited.
/// </summary>
public class QuotaService
{
    private static readonly string[] AllowedLimitTypes = { "Students", "Videos", "StorageGB", "Courses" };
    private static readonly string[] AllowedOverrideModes = { "Inherit", "Limit", "Unlimited" };

    private readonly AuthorizationService _authorizationService;

    public QuotaService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Returns the effective limit for a limit type, or null when unlimited.
    /// </summary>
    public decimal? GetEffectiveLimit(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string limitType)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ValidateLimitType(limitType);

        TeacherSubscription? subscription = GetRequiredActiveSubscription(connectionFactory, teacherSpaceId);
        TeacherPlan? plan = TeacherPlan.GetById(connectionFactory, subscription.TeacherPlanId);
        if (plan is null)
        {
            throw new InvalidOperationException("The active subscription references a missing plan.");
        }

        TeacherQuotaOverride? quotaOverride = TeacherQuotaOverride.GetAll(connectionFactory)
            .FirstOrDefault(item => item.TeacherSpaceId == teacherSpaceId && item.LimitType == limitType);

        if (quotaOverride is not null)
        {
            if (quotaOverride.OverrideMode == "Unlimited")
            {
                return null;
            }

            if (quotaOverride.OverrideMode == "Limit")
            {
                return quotaOverride.OverrideValue
                    ?? throw new InvalidOperationException("A Limit override must have a value.");
            }
        }

        return limitType switch
        {
            "Students" => plan.MaxStudents,
            "Videos" => plan.MaxVideos,
            "StorageGB" => plan.MaxStorageGB,
            "Courses" => plan.MaxCourses,
            _ => throw new ArgumentException("Unknown limit type.", nameof(limitType))
        };
    }

    public int GetStudentUsage(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return SpaceMember.GetAll(connectionFactory).Count(member =>
            member.TeacherSpaceId == teacherSpaceId &&
            member.Status == "Active" &&
            StudentProfile.GetById(connectionFactory, member.PersonId) is not null);
    }

    public int GetCourseUsage(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Course.GetAll(connectionFactory).Count(course =>
            course.TeacherSpaceId == teacherSpaceId && !course.IsDeleted);
    }

    public int GetVideoUsage(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return GetActiveSpaceVideos(connectionFactory, teacherSpaceId).Count;
    }

    public decimal GetStorageUsageGB(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return GetActiveSpaceVideos(connectionFactory, teacherSpaceId)
            .Sum(video => video.ProviderStorageGB ?? 0m);
    }

    /// <summary>
    /// Returns true when adding the requested amount stays within the effective limit.
    /// </summary>
    public bool CanAdd(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string limitType,
        decimal additionalAmount)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (additionalAmount < 0)
        {
            throw new ArgumentException("Additional amount cannot be negative.", nameof(additionalAmount));
        }

        decimal? limit = GetEffectiveLimit(connectionFactory, teacherSpaceId, limitType);
        if (limit is null)
        {
            return true;
        }

        decimal currentUsage = limitType switch
        {
            "Students" => GetStudentUsage(connectionFactory, teacherSpaceId),
            "Videos" => GetVideoUsage(connectionFactory, teacherSpaceId),
            "StorageGB" => GetStorageUsageGB(connectionFactory, teacherSpaceId),
            "Courses" => GetCourseUsage(connectionFactory, teacherSpaceId),
            _ => throw new ArgumentException("Unknown limit type.", nameof(limitType))
        };

        return currentUsage + additionalAmount <= limit.Value;
    }

    /// <summary>
    /// Sets a per-teacher override. Only PlatformAdmin can change quota overrides.
    /// </summary>
    public bool SetOverride(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string limitType,
        string overrideMode,
        decimal? overrideValue,
        long changedByPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ValidateLimitType(limitType);

        if (!AllowedOverrideModes.Contains(overrideMode))
        {
            throw new ArgumentException("Override mode must be Inherit, Limit, or Unlimited.", nameof(overrideMode));
        }

        if (!_authorizationService.IsPlatformAdmin(connectionFactory, changedByPersonId))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can override teacher quotas.");
        }

        if (TeacherSpace.GetById(connectionFactory, teacherSpaceId) is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        if (Person.GetById(connectionFactory, changedByPersonId) is null)
        {
            throw new InvalidOperationException("The changing person does not exist.");
        }

        if (overrideMode == "Limit")
        {
            if (overrideValue is null || overrideValue < 0)
            {
                throw new ArgumentException("Limit mode requires a nonnegative value.", nameof(overrideValue));
            }

            if (limitType != "StorageGB" && overrideValue.Value != decimal.Truncate(overrideValue.Value))
            {
                throw new ArgumentException("This limit type requires a whole-number value.", nameof(overrideValue));
            }
        }
        else if (overrideValue is not null)
        {
            throw new ArgumentException("Inherit and Unlimited modes must not have a value.", nameof(overrideValue));
        }

        TeacherQuotaOverride? existing = TeacherQuotaOverride.GetAll(connectionFactory)
            .FirstOrDefault(item => item.TeacherSpaceId == teacherSpaceId && item.LimitType == limitType);

        if (existing is null)
        {
            TeacherQuotaOverride.Insert(
                connectionFactory,
                new TeacherQuotaOverride
                {
                    TeacherSpaceId = teacherSpaceId,
                    LimitType = limitType,
                    OverrideMode = overrideMode,
                    OverrideValue = overrideValue,
                    ChangedByPersonId = changedByPersonId
                });
            return true;
        }

        existing.OverrideMode = overrideMode;
        existing.OverrideValue = overrideValue;
        existing.ChangedByPersonId = changedByPersonId;
        return TeacherQuotaOverride.Update(connectionFactory, existing);
    }

    private static TeacherSubscription GetRequiredActiveSubscription(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId)
    {
        TeacherSubscription? subscription = TeacherSubscription.GetAll(connectionFactory)
            .FirstOrDefault(item => item.TeacherSpaceId == teacherSpaceId && item.Status == "Active");

        if (subscription is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not have an Active subscription.");
        }

        return subscription;
    }

    private static List<Video> GetActiveSpaceVideos(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId)
    {
        List<long> courseIds = Course.GetAll(connectionFactory)
            .Where(course => course.TeacherSpaceId == teacherSpaceId)
            .Select(course => course.CourseId)
            .ToList();

        HashSet<long> sectionIds = CourseSection.GetAll(connectionFactory)
            .Where(section => courseIds.Contains(section.CourseId))
            .Select(section => section.CourseSectionId)
            .ToHashSet();

        HashSet<long> lessonIds = Lesson.GetAll(connectionFactory)
            .Where(lesson => sectionIds.Contains(lesson.CourseSectionId))
            .Select(lesson => lesson.LessonId)
            .ToHashSet();

        HashSet<string> activeStatuses = new HashSet<string> { "Pending", "Processing", "Ready" };
        return Video.GetAll(connectionFactory)
            .Where(video => lessonIds.Contains(video.LessonId) && activeStatuses.Contains(video.ProcessingStatus))
            .ToList();
    }

    private static void ValidateLimitType(string limitType)
    {
        if (!AllowedLimitTypes.Contains(limitType))
        {
            throw new ArgumentException(
                "Limit type must be Students, Videos, StorageGB, or Courses.",
                nameof(limitType));
        }
    }
}
