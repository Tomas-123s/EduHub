using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages teacher subscriptions using plan duration and one active subscription per space.
/// </summary>
public class TeacherSubscriptionService
{
    /// <summary>
    /// Creates a Pending or Active subscription using the selected plan's duration.
    /// </summary>
    public async Task<long> CreateAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long teacherPlanId,
        DateTime startedAt,
        bool activateImmediately = false,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        TeacherPlan? plan = await TeacherPlan.GetByIdAsync(connectionFactory, teacherPlanId, cancellationToken: cancellationToken);
        if (plan is null || !plan.IsActive)
        {
            throw new InvalidOperationException("The selected plan does not exist or is inactive.");
        }

        DateTime start = startedAt.ToUniversalTime();
        DateTime expires = start.AddDays(plan.DurationDays);
        if (start >= expires)
        {
            throw new ArgumentException("Subscription start must be before expiration.");
        }

        if (activateImmediately)
        {
            TeacherSubscription? active = await TeacherSubscription.GetActiveByTeacherSpaceIdAsync(
                connectionFactory,
                teacherSpaceId,
                cancellationToken: cancellationToken);
            if (active is not null)
            {
                throw new InvalidOperationException("The TeacherSpace already has an Active subscription.");
            }
        }

        try
        {
            return await TeacherSubscription.InsertAsync(
                connectionFactory,
                new TeacherSubscription
                {
                    TeacherSpaceId = teacherSpaceId,
                    TeacherPlanId = teacherPlanId,
                    StartedAt = start,
                    ExpiresAt = expires,
                    Status = activateImmediately ? "Active" : "Pending"
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.", exception);
        }
    }

    /// <summary>
    /// Activates a Pending subscription when no other Active subscription exists for the space.
    /// </summary>
    public async Task<bool> ActivateAsync(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSubscription? subscription = await TeacherSubscription.GetByIdAsync(connectionFactory, teacherSubscriptionId, cancellationToken: cancellationToken);
        if (subscription is null)
        {
            return false;
        }

        if (subscription.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending subscription can be activated.");
        }

        TeacherSubscription? active = await TeacherSubscription.GetActiveByTeacherSpaceIdExcludingAsync(
            connectionFactory,
            subscription.TeacherSpaceId,
            subscription.TeacherSubscriptionId,
            cancellationToken: cancellationToken);
        if (active is not null)
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.");
        }

        subscription.Status = "Active";
        try
        {
            return await TeacherSubscription.UpdateAsync(connectionFactory, subscription, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.", exception);
        }
    }

    public async Task<bool> CancelAsync(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        return await ChangeStatusAsync(connectionFactory, teacherSubscriptionId, "Cancelled", new[] { "Pending", "Active" }, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Marks a subscription Expired only after its ExpiresAt time has been reached.
    /// </summary>
    public async Task<bool> ExpireAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId,
        DateTime? atUtc = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSubscription? subscription = await TeacherSubscription.GetByIdAsync(connectionFactory, teacherSubscriptionId, cancellationToken: cancellationToken);
        if (subscription is null)
        {
            return false;
        }

        if (subscription.Status != "Pending" && subscription.Status != "Active")
        {
            throw new InvalidOperationException(
                $"A subscription with status {subscription.Status} cannot change to Expired.");
        }

        DateTime now = (atUtc ?? DateTime.UtcNow).ToUniversalTime();
        if (now < subscription.ExpiresAt)
        {
            throw new InvalidOperationException("The subscription has not reached its expiration time.");
        }

        subscription.Status = "Expired";
        return await TeacherSubscription.UpdateAsync(connectionFactory, subscription, cancellationToken: cancellationToken);
    }

    public async Task<TeacherSubscription?> GetActiveForSpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSubscription.GetActiveByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            cancellationToken: cancellationToken);
    }

    public async Task<List<TeacherSubscription>> GetBySpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return (await TeacherSubscription.GetByTeacherSpaceIdAsync(
                connectionFactory,
                teacherSpaceId,
                cancellationToken: cancellationToken))
            .OrderByDescending(s => s.CreatedAt)
            .ToList();
    }

    private static async Task<bool> ChangeStatusAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId,
        string newStatus,
        string[] allowedCurrentStatuses,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSubscription? subscription = await TeacherSubscription.GetByIdAsync(connectionFactory, teacherSubscriptionId, cancellationToken: cancellationToken);
        if (subscription is null)
        {
            return false;
        }

        if (!allowedCurrentStatuses.Contains(subscription.Status))
        {
            throw new InvalidOperationException(
                $"A subscription with status {subscription.Status} cannot change to {newStatus}.");
        }

        subscription.Status = newStatus;
        return await TeacherSubscription.UpdateAsync(connectionFactory, subscription, cancellationToken: cancellationToken);
    }
}
