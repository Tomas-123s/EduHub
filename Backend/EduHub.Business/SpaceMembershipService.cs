using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages TeacherSpace memberships and individual member permission overrides.
/// Old membership rows are ended, never reactivated or erased.
/// </summary>
public class SpaceMembershipService
{
    private static readonly string[] EndStatuses = { "Ended", "Removed" };
    private static readonly string[] PermissionEffects = { "Allow", "Deny" };
    private readonly AuthorizationService _authorizationService;

    public SpaceMembershipService(AuthorizationService authorizationService)
    {
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Adds a new Active membership for a Student or Assistant account.
    /// </summary>
    public async Task<long> AddMemberAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        return await AddMemberAsync(
            connectionFactory,
            teacherSpaceId,
            personId,
            roleId,
            accessExpiresAt: null,
            cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Adds a membership with an optional access expiry, used by prepaid Offline coupons.
    /// </summary>
    public async Task<long> AddMemberAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        long roleId,
        DateTime? accessExpiresAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status != "Active")
        {
            throw new InvalidOperationException("Members can only be added to an Active TeacherSpace.");
        }

        Role? role = await Role.GetByIdAsync(connectionFactory, roleId, cancellationToken: cancellationToken);
        if (role is null || !role.IsActive || role.Scope != "TeacherSpace")
        {
            throw new InvalidOperationException("Membership requires an active TeacherSpace role.");
        }

        UserAccount? account = await UserAccount.GetByPersonIdAsync(connectionFactory, personId, cancellationToken: cancellationToken);
        if (account is null || account.AccountStatus != "Active")
        {
            throw new InvalidOperationException("The member must have an Active account.");
        }

        if (account.AccountType == "Student")
        {
            if (await StudentProfile.GetByIdAsync(connectionFactory, personId, cancellationToken: cancellationToken) is null)
            {
                throw new InvalidOperationException("The student profile is missing.");
            }
        }
        else if (account.AccountType == "Assistant")
        {
            if (await AssistantProfile.GetByIdAsync(connectionFactory, personId, cancellationToken: cancellationToken) is null)
            {
                throw new InvalidOperationException("The assistant profile is missing.");
            }
        }
        else
        {
            throw new InvalidOperationException("Only Student and Assistant accounts can be space members.");
        }

        if (accessExpiresAt is not null && accessExpiresAt <= DateTime.UtcNow)
        {
            throw new ArgumentOutOfRangeException(nameof(accessExpiresAt), "Membership expiry must be in the future.");
        }

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        DateTime nowUtc = DateTime.UtcNow;
        await SpaceMember.EndExpiredMembershipAsync(transaction, teacherSpaceId, personId, nowUtc, cancellationToken);

        SpaceMember? activeMembership = await SpaceMember.GetActiveByTeacherSpaceAndPersonIdAsync(
            transaction,
            teacherSpaceId,
            personId,
            cancellationToken);
        if (activeMembership is not null)
        {
            throw new InvalidOperationException("This person already has an Active membership in the TeacherSpace.");
        }

        try
        {
            long memberId = await SpaceMember.InsertAsync(
                transaction,
                new SpaceMember
                {
                    TeacherSpaceId = teacherSpaceId,
                    PersonId = personId,
                    RoleId = roleId,
                    Status = "Active",
                    AccessExpiresAt = accessExpiresAt
                },
                cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return memberId;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "This person already has an Active membership in the TeacherSpace.",
                exception);
        }
    }

    /// <summary>
    /// Ends an Active membership as Ended or Removed. The row is kept as history.
    /// </summary>
    public async Task<bool> EndMembershipAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        string newStatus,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanStatus = InputValidator.RequireChoice(newStatus, EndStatuses, nameof(newStatus));

        SpaceMember? member = await SpaceMember.GetByIdAsync(connectionFactory, spaceMemberId, cancellationToken: cancellationToken);
        if (member is null)
        {
            return false;
        }

        if (member.Status != "Active")
        {
            throw new InvalidOperationException("Only an Active membership can be ended.");
        }

        member.Status = cleanStatus;
        member.EndedAt = DateTime.UtcNow;
        return await SpaceMember.UpdateAsync(connectionFactory, member, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Adds or changes an individual Allow/Deny override for a member.
    /// </summary>
    public async Task<bool> SetPermissionOverrideAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        long permissionId,
        string effect,
        long assignedByPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanEffect = InputValidator.RequireChoice(effect, PermissionEffects, nameof(effect));

        SpaceMember? member = await SpaceMember.GetByIdAsync(connectionFactory, spaceMemberId, cancellationToken: cancellationToken);
        if (member is null || member.Status != "Active")
        {
            throw new InvalidOperationException("Permission overrides require an Active member.");
        }

        Permission? permission = await Permission.GetByIdAsync(connectionFactory, permissionId, cancellationToken: cancellationToken);
        if (permission is null || permission.Scope != "TeacherSpace")
        {
            throw new InvalidOperationException("Only TeacherSpace permissions can be assigned to a member.");
        }

        if (await Person.GetByIdAsync(connectionFactory, assignedByPersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The assigning person does not exist.");
        }

        List<SpaceMemberPermission> existingOverrides = await SpaceMemberPermission.GetBySpaceMemberIdAsync(
            connectionFactory,
            spaceMemberId,
            cancellationToken: cancellationToken);
        SpaceMemberPermission? existing = existingOverrides
            .FirstOrDefault(item => item.PermissionId == permissionId);

        if (existing is null)
        {
            try
            {
                await SpaceMemberPermission.InsertAsync(
                    connectionFactory,
                    new SpaceMemberPermission
                    {
                        SpaceMemberId = spaceMemberId,
                        PermissionId = permissionId,
                        Effect = cleanEffect,
                        AssignedByPersonId = assignedByPersonId
                    }, cancellationToken: cancellationToken);
                return true;
            }
            catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
            {
                throw new InvalidOperationException(
                    "The member permission override was changed at the same time. Try again.",
                    exception);
            }
        }

        existing.Effect = cleanEffect;
        existing.AssignedByPersonId = assignedByPersonId;
        return await SpaceMemberPermission.UpdateAsync(connectionFactory, existing, cancellationToken: cancellationToken);
    }

    public async Task<bool> RemovePermissionOverrideAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberPermissionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await SpaceMemberPermission.DeleteAsync(connectionFactory, spaceMemberPermissionId, cancellationToken: cancellationToken);
    }

    public async Task<List<SpaceMember>> GetMembersAsync(DatabaseConnectionFactory connectionFactory, long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await SpaceMember.GetByTeacherSpaceIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
    }

    public async Task<List<PersonLookupResult>> SearchAvailableStudentsAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string search,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        if (string.IsNullOrWhiteSpace(search))
        {
            return new List<PersonLookupResult>();
        }

        return await PersonLookupResult.SearchAvailableStudentsForSpaceAsync(
            connectionFactory, teacherSpaceId, search, cancellationToken);
    }

    public async Task<List<Role>> GetAvailableMemberRolesAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        List<Role> roles = await Role.GetAllAsync(connectionFactory, cancellationToken);
        return roles.Where(role => role.Scope == "TeacherSpace" && role.IsActive).ToList();
    }

    public async Task<List<MemberPermissionStatus>> GetMemberPermissionStatusesAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long spaceMemberId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        SpaceMember member = await SpaceMember.GetByIdAsync(
            connectionFactory, spaceMemberId, cancellationToken: cancellationToken)
            ?? throw new KeyNotFoundException("Space member not found.");
        if (member.TeacherSpaceId != teacherSpaceId)
        {
            throw new UnauthorizedAccessException("Space member belongs to a different TeacherSpace.");
        }

        List<Permission> permissions = await Permission.GetByScopeAsync(
            connectionFactory, "TeacherSpace", cancellationToken);
        HashSet<string> enabledKeys = await _authorizationService.GetTeacherSpacePermissionsAsync(
            connectionFactory, spaceMemberId, cancellationToken);

        return permissions.Select(permission => new MemberPermissionStatus
        {
            PermissionId = permission.PermissionId,
            PermissionKey = permission.PermissionKey,
            Description = permission.Description,
            IsEnabled = enabledKeys.Contains(permission.PermissionKey)
        }).ToList();
    }

    public async Task<SpaceMember?> GetActiveMembershipAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await SpaceMember.GetActiveByTeacherSpaceAndPersonIdAsync(
            connectionFactory,
            teacherSpaceId,
            personId,
            cancellationToken: cancellationToken);
    }
}
