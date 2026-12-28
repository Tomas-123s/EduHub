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
    private static readonly string[] ResolveStatuses = { "Resolved", "Waived" };

    /// <summary>
    /// Adds an active blocking reason and suspends the TeacherSpace when needed.
    /// </summary>
    public async Task<long> AddBlockingReasonAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string reasonType,
        long? monthlyCommissionStatementId = null,
        long? teacherSubscriptionId = null,
        long? spacePreservationRecordId = null,
        long? createdByPersonId = null,
        string? details = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanReasonType = InputValidator.RequireChoice(reasonType, AllowedReasonTypes, nameof(reasonType));
        string? cleanDetails = InputValidator.OptionalText(details, nameof(details), 1000);

        ValidateReference(
            cleanReasonType,
            monthlyCommissionStatementId,
            teacherSubscriptionId,
            spacePreservationRecordId);

        try
        {
            await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

            TeacherSpace? space = await TeacherSpace.GetByIdAsync(transaction, teacherSpaceId, cancellationToken: cancellationToken);
            if (space is null)
            {
                throw new InvalidOperationException("The TeacherSpace does not exist.");
            }

            if (space.Status == "Deleted")
            {
                throw new InvalidOperationException("A deleted TeacherSpace cannot receive a blocking reason.");
            }

            Person? actor = createdByPersonId is null
                ? null
                : await Person.GetByIdAsync(transaction, createdByPersonId.Value, cancellationToken: cancellationToken);
            if (createdByPersonId is not null && actor is null)
            {
                throw new InvalidOperationException("The blocking reason actor does not exist.");
            }

            List<SpaceBlockingReason> activeReasons = await SpaceBlockingReason.GetActiveByTeacherSpaceIdAsync(
                transaction,
                teacherSpaceId,
                cancellationToken: cancellationToken);
            bool duplicate = activeReasons.Any(reason =>
                reason.ReasonType == cleanReasonType &&
                reason.MonthlyCommissionStatementId == monthlyCommissionStatementId &&
                reason.TeacherSubscriptionId == teacherSubscriptionId &&
                reason.SpacePreservationRecordId == spacePreservationRecordId);
            if (duplicate)
            {
                throw new InvalidOperationException("An active blocking reason already exists for this obligation.");
            }

            long reasonId = await SpaceBlockingReason.InsertAsync(
                transaction,
                new SpaceBlockingReason
                {
                    TeacherSpaceId = teacherSpaceId,
                    ReasonType = cleanReasonType,
                    Status = "Active",
                    MonthlyCommissionStatementId = monthlyCommissionStatementId,
                    TeacherSubscriptionId = teacherSubscriptionId,
                    SpacePreservationRecordId = spacePreservationRecordId,
                    Details = cleanDetails,
                    CreatedByPersonId = createdByPersonId
                }, cancellationToken: cancellationToken);

            await SuspendSpaceAsync(
                transaction,
                space,
                reasonId,
                actor,
                cleanDetails ?? cleanReasonType,
                cancellationToken);

            await transaction.CommitAsync(cancellationToken);
            return reasonId;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "An active blocking reason already exists for this obligation.",
                exception);
        }
    }

    /// <summary>
    /// Resolves or waives one blocking reason. Reactivates a Suspended space only when
    /// no active blocking reasons remain.
    /// </summary>
    public async Task<bool> ResolveBlockingReasonAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceBlockingReasonId,
        long resolvedByPersonId,
        string newStatus,
        string? resolutionNote = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanStatus = InputValidator.RequireChoice(newStatus, ResolveStatuses, nameof(newStatus));
        string? cleanNote = InputValidator.OptionalText(resolutionNote, nameof(resolutionNote), 1000);

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

        SpaceBlockingReason? reason = await SpaceBlockingReason.GetByIdAsync(
            transaction,
            spaceBlockingReasonId,
            cancellationToken: cancellationToken);
        if (reason is null)
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }

        if (reason.Status != "Active")
        {
            throw new InvalidOperationException("Only an Active blocking reason can be resolved.");
        }

        Person? actor = await Person.GetByIdAsync(transaction, resolvedByPersonId, cancellationToken: cancellationToken);
        if (actor is null)
        {
            throw new InvalidOperationException("The resolving person does not exist.");
        }

        reason.Status = cleanStatus;
        reason.ResolvedAt = DateTime.UtcNow;
        reason.ResolvedByPersonId = resolvedByPersonId;
        await SpaceBlockingReason.UpdateAsync(transaction, reason, cancellationToken: cancellationToken);

        List<SpaceBlockingReason> activeReasons = await SpaceBlockingReason.GetActiveByTeacherSpaceIdAsync(
            transaction,
            reason.TeacherSpaceId,
            cancellationToken: cancellationToken);
        if (activeReasons.Count > 0)
        {
            await transaction.CommitAsync(cancellationToken);
            return true;
        }

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(transaction, reason.TeacherSpaceId, cancellationToken: cancellationToken);
        if (space is not null && space.Status == "Suspended")
        {
            string oldStatus = space.Status;
            space.Status = "Active";
            await TeacherSpace.UpdateAsync(transaction, space, cancellationToken: cancellationToken);

            await TeacherSpaceStatusHistory.InsertAsync(
                transaction,
                new TeacherSpaceStatusHistory
                {
                    TeacherSpaceId = space.TeacherSpaceId,
                    OldStatus = oldStatus,
                    NewStatus = "Active",
                    SpaceBlockingReasonId = reason.SpaceBlockingReasonId,
                    ActorPersonId = actor.PersonId,
                    ActorNameSnapshot = actor.FullName,
                    Reason = cleanNote ?? "All blocking reasons resolved."
                }, cancellationToken: cancellationToken);
        }

        await transaction.CommitAsync(cancellationToken);
        return true;
    }

    public async Task<List<SpaceBlockingReason>> GetActiveReasonsAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await SpaceBlockingReason.GetActiveByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            cancellationToken: cancellationToken);
    }

    public async Task<List<TeacherSpaceStatusHistory>> GetStatusHistoryAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await TeacherSpaceStatusHistory.GetByTeacherSpaceIdAsync(
            connectionFactory,
            teacherSpaceId,
            cancellationToken: cancellationToken);
    }

    private static async Task SuspendSpaceAsync(
        DatabaseTransaction transaction,
        TeacherSpace space,
        long blockingReasonId,
        Person? actor,
        string reasonText,
        CancellationToken cancellationToken = default)
    {
        if (space.Status == "Suspended")
        {
            return;
        }

        string oldStatus = space.Status;
        space.Status = "Suspended";
        await TeacherSpace.UpdateAsync(transaction, space, cancellationToken: cancellationToken);

        await TeacherSpaceStatusHistory.InsertAsync(
            transaction,
            new TeacherSpaceStatusHistory
            {
                TeacherSpaceId = space.TeacherSpaceId,
                OldStatus = oldStatus,
                NewStatus = "Suspended",
                SpaceBlockingReasonId = blockingReasonId,
                ActorPersonId = actor?.PersonId,
                ActorNameSnapshot = actor?.FullName,
                Reason = reasonText
            }, cancellationToken: cancellationToken);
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
