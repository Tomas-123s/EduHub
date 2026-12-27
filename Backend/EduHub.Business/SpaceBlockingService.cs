using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Tracks independent TeacherSpace blocking reasons and keeps status history.
/// A space is reactivated only after every active blocking reason is resolved.
/// </summary>
public class SpaceBlockingService
{
    private static readonly string[] AllowedReasonTypes =
    {
        "UnpaidCommission",
        "ExpiredSubscription",
        "UnpaidPreservation",
        "AdministrativeSuspension"
    };

    /// <summary>
    /// Adds an active blocking reason and suspends the TeacherSpace when needed.
    /// </summary>
    public long AddBlockingReason(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string reasonType,
        long? monthlyCommissionStatementId = null,
        long? teacherSubscriptionId = null,
        long? spacePreservationRecordId = null,
        long? createdByPersonId = null,
        string? details = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!AllowedReasonTypes.Contains(reasonType))
        {
            throw new ArgumentException("Unknown blocking reason type.", nameof(reasonType));
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        if (space is null)
        {
            throw new InvalidOperationException("The TeacherSpace does not exist.");
        }

        if (space.Status == "Deleted")
        {
            throw new InvalidOperationException("A deleted TeacherSpace cannot receive a blocking reason.");
        }

        ValidateReference(
            reasonType,
            monthlyCommissionStatementId,
            teacherSubscriptionId,
            spacePreservationRecordId);

        if (createdByPersonId is not null && Person.GetById(connectionFactory, createdByPersonId.Value) is null)
        {
            throw new InvalidOperationException("The blocking reason actor does not exist.");
        }

        if (details is not null && details.Length > 1000)
        {
            throw new ArgumentException("Details must be 1000 characters or fewer.", nameof(details));
        }

        bool duplicate = SpaceBlockingReason.GetAll(connectionFactory).Any(reason =>
            reason.TeacherSpaceId == teacherSpaceId &&
            reason.Status == "Active" &&
            reason.ReasonType == reasonType &&
            reason.MonthlyCommissionStatementId == monthlyCommissionStatementId &&
            reason.TeacherSubscriptionId == teacherSubscriptionId &&
            reason.SpacePreservationRecordId == spacePreservationRecordId);

        if (duplicate)
        {
            throw new InvalidOperationException("An active blocking reason already exists for this obligation.");
        }

        long reasonId = SpaceBlockingReason.Insert(
            connectionFactory,
            new SpaceBlockingReason
            {
                TeacherSpaceId = teacherSpaceId,
                ReasonType = reasonType,
                Status = "Active",
                MonthlyCommissionStatementId = monthlyCommissionStatementId,
                TeacherSubscriptionId = teacherSubscriptionId,
                SpacePreservationRecordId = spacePreservationRecordId,
                Details = string.IsNullOrWhiteSpace(details) ? null : details.Trim(),
                CreatedByPersonId = createdByPersonId
            });

        SuspendSpace(connectionFactory, space, reasonId, createdByPersonId, details ?? reasonType);
        return reasonId;
    }

    /// <summary>
    /// Resolves or waives one blocking reason. Reactivates a Suspended space only when
    /// no active blocking reasons remain.
    /// </summary>
    public bool ResolveBlockingReason(
        DatabaseConnectionFactory connectionFactory,
        long spaceBlockingReasonId,
        long resolvedByPersonId,
        string newStatus,
        string? resolutionNote = null)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (newStatus != "Resolved" && newStatus != "Waived")
        {
            throw new ArgumentException("Blocking reason status must be Resolved or Waived.", nameof(newStatus));
        }

        SpaceBlockingReason? reason = SpaceBlockingReason.GetById(connectionFactory, spaceBlockingReasonId);
        if (reason is null)
        {
            return false;
        }

        if (reason.Status != "Active")
        {
            throw new InvalidOperationException("Only an Active blocking reason can be resolved.");
        }

        Person? actor = Person.GetById(connectionFactory, resolvedByPersonId);
        if (actor is null)
        {
            throw new InvalidOperationException("The resolving person does not exist.");
        }

        reason.Status = newStatus;
        reason.ResolvedAt = DateTime.UtcNow;
        reason.ResolvedByPersonId = resolvedByPersonId;
        SpaceBlockingReason.Update(connectionFactory, reason);

        bool hasActiveReasons = SpaceBlockingReason.GetAll(connectionFactory).Any(item =>
            item.TeacherSpaceId == reason.TeacherSpaceId && item.Status == "Active");
        if (hasActiveReasons)
        {
            return true;
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, reason.TeacherSpaceId);
        if (space is not null && space.Status == "Suspended")
        {
            string oldStatus = space.Status;
            space.Status = "Active";
            TeacherSpace.Update(connectionFactory, space);

            TeacherSpaceStatusHistory.Insert(
                connectionFactory,
                new TeacherSpaceStatusHistory
                {
                    TeacherSpaceId = space.TeacherSpaceId,
                    OldStatus = oldStatus,
                    NewStatus = "Active",
                    SpaceBlockingReasonId = reason.SpaceBlockingReasonId,
                    ActorPersonId = actor.PersonId,
                    ActorNameSnapshot = actor.FullName,
                    Reason = string.IsNullOrWhiteSpace(resolutionNote)
                        ? "All blocking reasons resolved."
                        : resolutionNote.Trim()
                });
        }

        return true;
    }

    public List<SpaceBlockingReason> GetActiveReasons(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return SpaceBlockingReason.GetAll(connectionFactory)
            .Where(reason => reason.TeacherSpaceId == teacherSpaceId && reason.Status == "Active")
            .ToList();
    }

    public List<TeacherSpaceStatusHistory> GetStatusHistory(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return TeacherSpaceStatusHistory.GetAll(connectionFactory)
            .Where(history => history.TeacherSpaceId == teacherSpaceId)
            .OrderByDescending(history => history.ChangedAt)
            .ToList();
    }

    private static void SuspendSpace(
        DatabaseConnectionFactory connectionFactory,
        TeacherSpace space,
        long blockingReasonId,
        long? actorPersonId,
        string reasonText)
    {
        if (space.Status == "Suspended")
        {
            return;
        }

        string oldStatus = space.Status;
        space.Status = "Suspended";
        TeacherSpace.Update(connectionFactory, space);

        Person? actor = actorPersonId is null
            ? null
            : Person.GetById(connectionFactory, actorPersonId.Value);

        TeacherSpaceStatusHistory.Insert(
            connectionFactory,
            new TeacherSpaceStatusHistory
            {
                TeacherSpaceId = space.TeacherSpaceId,
                OldStatus = oldStatus,
                NewStatus = "Suspended",
                SpaceBlockingReasonId = blockingReasonId,
                ActorPersonId = actor?.PersonId,
                ActorNameSnapshot = actor?.FullName,
                Reason = reasonText
            });
    }

    private static void ValidateReference(
        string reasonType,
        long? monthlyCommissionStatementId,
        long? teacherSubscriptionId,
        long? spacePreservationRecordId)
    {
        bool valid = reasonType switch
        {
            "UnpaidCommission" =>
                monthlyCommissionStatementId is not null &&
                teacherSubscriptionId is null &&
                spacePreservationRecordId is null,
            "ExpiredSubscription" =>
                monthlyCommissionStatementId is null &&
                teacherSubscriptionId is not null &&
                spacePreservationRecordId is null,
            "UnpaidPreservation" =>
                monthlyCommissionStatementId is null &&
                teacherSubscriptionId is null &&
                spacePreservationRecordId is not null,
            "AdministrativeSuspension" =>
                monthlyCommissionStatementId is null &&
                teacherSubscriptionId is null &&
                spacePreservationRecordId is null,
            _ => false
        };

        if (!valid)
        {
            throw new ArgumentException(
                "The blocking reason type must match exactly one related obligation reference.");
        }
    }
}
