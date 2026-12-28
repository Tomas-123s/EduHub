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
    public async Task<decimal?> GetEffectiveLimitAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string limitType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        string cleanLimitType = ValidateLimitType(limitType);

        TeacherSubscription subscription = await GetRequiredActiveSubscriptionAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        TeacherPlan? plan = await TeacherPlan.GetByIdAsync(connectionFactory, subscription.TeacherPlanId, cancellationToken: cancellationToken);
        if (plan is null)
        {
            throw new InvalidOperationException("The active subscription references a missing plan.");
        }

        TeacherQuotaOverride? quotaOverride = await TeacherQuotaOverride.GetByTeacherSpaceAndLimitTypeAsync(
            connectionFactory,
            teacherSpaceId,
            cleanLimitType,
            cancellationToken: cancellationToken);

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

        return cleanLimitType switch
        {
            "Students" => plan.MaxStudents,
            "Videos" => plan.MaxVideos,
            "StorageGB" => plan.MaxStorageGB,
            "Courses" => plan.MaxCourses,
            _ => throw new ArgumentException("Unknown limit type.", nameof(limitType))
        };
    }

    public async Task<int> GetStudentUsageAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await SpaceMember.CountActiveStudentsByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            cancellationToken: cancellationToken);
    }

    public async Task<int> GetCourseUsageAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await Course.GetByTeacherSpaceIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken))
            .Count(course => !course.IsDeleted);
    }

    public async Task<int> GetVideoUsageAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await GetActiveSpaceVideosAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken)).Count;
    }

    public async Task<decimal> GetStorageUsageGBAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await GetActiveSpaceVideosAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken))
            .Sum(video => video.ProviderStorageGB ?? 0m);
    }

    /// <summary>
    /// Returns true when adding the requested amount stays within the effective limit.
    /// </summary>
    public async Task<bool> CanAddAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string limitType,
        decimal additionalAmount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        string cleanLimitType = ValidateLimitType(limitType);
        InputValidator.RequireNonNegative(additionalAmount, nameof(additionalAmount));

        decimal? limit = await GetEffectiveLimitAsync(connectionFactory, teacherSpaceId, cleanLimitType, cancellationToken: cancellationToken);
        if (limit is null)
        {
            return true;
        }

        decimal currentUsage = cleanLimitType switch
        {
            "Students" => await GetStudentUsageAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken),
            "Videos" => await GetVideoUsageAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken),
            "StorageGB" => await GetStorageUsageGBAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken),
            "Courses" => await GetCourseUsageAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken),
            _ => throw new ArgumentException("Unknown limit type.", nameof(limitType))
        };

        return currentUsage + additionalAmount <= limit.Value;
    }

    /// <summary>
    /// Sets a per-teacher override. Only PlatformAdmin can change quota overrides.
    /// </summary>
    public async Task<bool> SetOverrideAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string limitType,
        string overrideMode,
        decimal? overrideValue,
        long changedByPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        string cleanLimitType = ValidateLimitType(limitType);
        string cleanOverrideMode = InputValidator.RequireChoice(overrideMode, AllowedOverrideModes, nameof(overrideMode));

        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, changedByPersonId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can override teacher quotas.");
        }

        if (await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        if (await Person.GetByIdAsync(connectionFactory, changedByPersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The changing person does not exist.");
        }

        if (cleanOverrideMode == "Limit")
        {
            if (overrideValue is null)
            {
                throw new ArgumentException("Limit mode requires a nonnegative value.", nameof(overrideValue));
            }

            InputValidator.RequireNonNegative(overrideValue.Value, nameof(overrideValue));

            if (cleanLimitType != "StorageGB" && overrideValue.Value != decimal.Truncate(overrideValue.Value))
            {
                throw new ArgumentException("This limit type requires a whole-number value.", nameof(overrideValue));
            }
        }
        else if (overrideValue is not null)
        {
            throw new ArgumentException("Inherit and Unlimited modes must not have a value.", nameof(overrideValue));
        }

        TeacherQuotaOverride? existing = await TeacherQuotaOverride.GetByTeacherSpaceAndLimitTypeAsync(
            connectionFactory,
            teacherSpaceId,
            cleanLimitType,
            cancellationToken: cancellationToken);

        if (existing is null)
        {
            try
            {
                await TeacherQuotaOverride.InsertAsync(
                    connectionFactory,
                    new TeacherQuotaOverride
                    {
                        TeacherSpaceId = teacherSpaceId,
                        LimitType = cleanLimitType,
                        OverrideMode = cleanOverrideMode,
                        OverrideValue = overrideValue,
                        ChangedByPersonId = changedByPersonId
                    }, cancellationToken: cancellationToken);
                return true;
            }
            catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
            {
                throw new InvalidOperationException(
                    "A quota override for this limit type was changed at the same time. Try again.",
                    exception);
            }
        }

        existing.OverrideMode = cleanOverrideMode;
        existing.OverrideValue = overrideValue;
        existing.ChangedByPersonId = changedByPersonId;
        return await TeacherQuotaOverride.UpdateAsync(connectionFactory, existing, cancellationToken: cancellationToken);
    }

    private static async Task<TeacherSubscription> GetRequiredActiveSubscriptionAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        TeacherSubscription? subscription = await TeacherSubscription.GetActiveByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            cancellationToken: cancellationToken);

        if (subscription is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not have an Active subscription.");
        }

        return subscription;
    }

    private static async Task<List<Video>> GetActiveSpaceVideosAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        return await Video.GetActiveByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            cancellationToken: cancellationToken);
    }

    private static string ValidateLimitType(string limitType)
    {
        return InputValidator.RequireChoice(limitType, AllowedLimitTypes, nameof(limitType));
    }
}
