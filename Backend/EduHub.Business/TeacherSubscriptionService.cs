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
    public long Create(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long teacherPlanId,
        DateTime startedAt,
        bool activateImmediately = false)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (TeacherSpace.GetById(connectionFactory, teacherSpaceId) is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        TeacherPlan? plan = TeacherPlan.GetById(connectionFactory, teacherPlanId);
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

        if (activateImmediately && GetActiveForSpace(connectionFactory, teacherSpaceId) is not null)
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.");
        }

        return TeacherSubscription.Insert(
            connectionFactory,
            new TeacherSubscription
            {
                TeacherSpaceId = teacherSpaceId,
                TeacherPlanId = teacherPlanId,
                StartedAt = start,
                ExpiresAt = expires,
                Status = activateImmediately ? "Active" : "Pending"
            });
    }

    /// <summary>
    /// Activates a Pending subscription when no other Active subscription exists for the space.
    /// </summary>
    public bool Activate(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSubscription? subscription = TeacherSubscription.GetById(connectionFactory, teacherSubscriptionId);
        if (subscription is null)
        {
            return false;
        }

        if (subscription.Status != "Pending")
        {
            throw new InvalidOperationException("Only a Pending subscription can be activated.");
        }

        TeacherSubscription? active = GetActiveForSpace(connectionFactory, subscription.TeacherSpaceId);
        if (active is not null && active.TeacherSubscriptionId != subscription.TeacherSubscriptionId)
        {
            throw new InvalidOperationException("The TeacherSpace already has an Active subscription.");
        }

        subscription.Status = "Active";
        return TeacherSubscription.Update(connectionFactory, subscription);
    }

    public bool Cancel(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionId)
    {
        return ChangeStatus(connectionFactory, teacherSubscriptionId, "Cancelled", new[] { "Pending", "Active" });
    }

    /// <summary>
    /// Marks a subscription Expired only after its ExpiresAt time has been reached.
    /// </summary>
    public bool Expire(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId,
        DateTime? atUtc = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSubscription? subscription = TeacherSubscription.GetById(connectionFactory, teacherSubscriptionId);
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
        return TeacherSubscription.Update(connectionFactory, subscription);
    }

    public TeacherSubscription? GetActiveForSpace(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherSubscription.GetAll(connectionFactory)
            .FirstOrDefault(s => s.TeacherSpaceId == teacherSpaceId && s.Status == "Active");
    }

    public List<TeacherSubscription> GetBySpace(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherSubscription.GetAll(connectionFactory)
            .Where(s => s.TeacherSpaceId == teacherSpaceId)
            .OrderByDescending(s => s.CreatedAt)
            .ToList();
    }

    private static bool ChangeStatus(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId,
        string newStatus,
        string[] allowedCurrentStatuses)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSubscription? subscription = TeacherSubscription.GetById(connectionFactory, teacherSubscriptionId);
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
        return TeacherSubscription.Update(connectionFactory, subscription);
    }
}
