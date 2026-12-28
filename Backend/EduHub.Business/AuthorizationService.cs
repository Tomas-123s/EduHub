using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Evaluates platform roles and TeacherSpace permissions.
/// TeacherSpace permissions use the approved order: role base, individual Allow adds,
/// and individual Deny overrides both role and Allow.
/// </summary>
public class AuthorizationService
{
    /// <summary>
    /// Returns true when the person has an Active account with the global PlatformAdmin role.
    /// </summary>
    public async Task<bool> IsPlatformAdminAsync(DatabaseConnectionFactory connectionFactory, long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        UserAccount? account = await UserAccount.GetByPersonIdAsync(connectionFactory, personId, cancellationToken: cancellationToken);
        if (account is null || account.AccountStatus != "Active")
        {
            return false;
        }

        return await Role.IsAssignedToUserAsync(
            connectionFactory,
            account.UserAccountId,
            "Global",
            "PlatformAdmin",
            cancellationToken);
    }

    /// <summary>
    /// Returns true when the person is an Active TeacherSpace owner.
    /// </summary>
    public async Task<bool> IsSpaceOwnerAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken);
        return space is not null && space.OwnerPersonId == personId;
    }

    /// <summary>
    /// Checks a global permission through the person's active global roles.
    /// PlatformAdmin always has platform permissions.
    /// </summary>
    public async Task<bool> HasPlatformPermissionAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        string permissionKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(permissionKey))
        {
            throw new ArgumentException("Permission key is required.", nameof(permissionKey));
        }

        if (await IsPlatformAdminAsync(connectionFactory, personId, cancellationToken: cancellationToken))
        {
            return true;
        }

        UserAccount? account = await UserAccount.GetByPersonIdAsync(connectionFactory, personId, cancellationToken: cancellationToken);
        if (account is null || account.AccountStatus != "Active")
        {
            return false;
        }

        Permission? permission = await Permission.GetByPermissionKeyAsync(
            connectionFactory,
            permissionKey,
            cancellationToken: cancellationToken);
        if (permission is null || permission.Scope != "Global")
        {
            return false;
        }

        return await RolePermission.HasForActiveGlobalRoleAsync(
            connectionFactory,
            account.UserAccountId,
            permission.PermissionId,
            cancellationToken);
    }

    /// <summary>
    /// Returns the effective TeacherSpace permission keys for an active member.
    /// </summary>
    public async Task<HashSet<string>> GetTeacherSpacePermissionsAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);

        SpaceMember? member = await SpaceMember.GetByIdAsync(connectionFactory, spaceMemberId, cancellationToken: cancellationToken);
        if (member is null || member.Status != "Active")
        {
            return result;
        }

        Role? role = await Role.GetByIdAsync(connectionFactory, member.RoleId, cancellationToken: cancellationToken);
        if (role is null || !role.IsActive || role.Scope != "TeacherSpace")
        {
            return result;
        }

        Dictionary<long, string> permissionKeys = (await Permission.GetByScopeAsync(
                connectionFactory,
                "TeacherSpace",
                cancellationToken: cancellationToken))
            .ToDictionary(p => p.PermissionId, p => p.PermissionKey);

        HashSet<long> rolePermissionIds = (await RolePermission.GetByRoleIdAsync(
                connectionFactory,
                role.RoleId,
                cancellationToken: cancellationToken))
            .Select(rp => rp.PermissionId)
            .ToHashSet();

        foreach (long permissionId in rolePermissionIds)
        {
            if (permissionKeys.TryGetValue(permissionId, out string? key))
            {
                result.Add(key);
            }
        }

        List<SpaceMemberPermission> overrides = await SpaceMemberPermission.GetBySpaceMemberIdAsync(
            connectionFactory,
            member.SpaceMemberId,
            cancellationToken: cancellationToken);

        foreach (SpaceMemberPermission item in overrides.Where(p => p.Effect == "Allow"))
        {
            if (permissionKeys.TryGetValue(item.PermissionId, out string? key))
            {
                result.Add(key);
            }
        }

        foreach (SpaceMemberPermission item in overrides.Where(p => p.Effect == "Deny"))
        {
            if (permissionKeys.TryGetValue(item.PermissionId, out string? key))
            {
                result.Remove(key);
            }
        }

        return result;
    }

    /// <summary>
    /// Checks one permission for an active member of an Active TeacherSpace.
    /// </summary>
    public async Task<bool> HasTeacherSpacePermissionAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        string permissionKey,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(permissionKey))
        {
            throw new ArgumentException("Permission key is required.", nameof(permissionKey));
        }

        SpaceMember? member = await SpaceMember.GetByIdAsync(connectionFactory, spaceMemberId, cancellationToken: cancellationToken);
        if (member is null || member.Status != "Active")
        {
            return false;
        }

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, member.TeacherSpaceId, cancellationToken: cancellationToken);
        if (space is null || space.Status != "Active")
        {
            return false;
        }

        return (await GetTeacherSpacePermissionsAsync(connectionFactory, spaceMemberId, cancellationToken: cancellationToken)).Contains(permissionKey);
    }
}
