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
    public bool IsPlatformAdmin(DatabaseConnectionFactory connectionFactory, long personId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        UserAccount? account = UserAccount.GetByPersonId(connectionFactory, personId);
        if (account is null || account.AccountStatus != "Active")
        {
            return false;
        }

        List<Role> roles = Role.GetAll(connectionFactory);
        HashSet<long> assignedRoleIds = UserRole.GetAll(connectionFactory)
            .Where(ur => ur.UserAccountId == account.UserAccountId)
            .Select(ur => ur.RoleId)
            .ToHashSet();

        return roles.Any(role =>
            assignedRoleIds.Contains(role.RoleId) &&
            role.Scope == "Global" &&
            role.IsActive &&
            role.Name == "PlatformAdmin");
    }

    /// <summary>
    /// Returns true when the person is an Active TeacherSpace owner.
    /// </summary>
    public bool IsSpaceOwner(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, teacherSpaceId);
        return space is not null && space.OwnerPersonId == personId;
    }

    /// <summary>
    /// Checks a global permission through the person's active global roles.
    /// PlatformAdmin always has platform permissions.
    /// </summary>
    public bool HasPlatformPermission(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        string permissionKey)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(permissionKey))
        {
            throw new ArgumentException("Permission key is required.", nameof(permissionKey));
        }

        if (IsPlatformAdmin(connectionFactory, personId))
        {
            return true;
        }

        UserAccount? account = UserAccount.GetByPersonId(connectionFactory, personId);
        if (account is null || account.AccountStatus != "Active")
        {
            return false;
        }

        Permission? permission = Permission.GetAll(connectionFactory)
            .FirstOrDefault(p => p.PermissionKey == permissionKey && p.Scope == "Global");
        if (permission is null)
        {
            return false;
        }

        HashSet<long> assignedRoleIds = UserRole.GetAll(connectionFactory)
            .Where(ur => ur.UserAccountId == account.UserAccountId)
            .Select(ur => ur.RoleId)
            .ToHashSet();

        HashSet<long> activeGlobalRoleIds = Role.GetAll(connectionFactory)
            .Where(role => role.Scope == "Global" && role.IsActive)
            .Select(role => role.RoleId)
            .ToHashSet();

        return RolePermission.GetAll(connectionFactory).Any(rp =>
            rp.PermissionId == permission.PermissionId &&
            assignedRoleIds.Contains(rp.RoleId) &&
            activeGlobalRoleIds.Contains(rp.RoleId));
    }

    /// <summary>
    /// Returns the effective TeacherSpace permission keys for an active member.
    /// </summary>
    public HashSet<string> GetTeacherSpacePermissions(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);

        SpaceMember? member = SpaceMember.GetById(connectionFactory, spaceMemberId);
        if (member is null || member.Status != "Active")
        {
            return result;
        }

        Role? role = Role.GetById(connectionFactory, member.RoleId);
        if (role is null || !role.IsActive || role.Scope != "TeacherSpace")
        {
            return result;
        }

        Dictionary<long, string> permissionKeys = Permission.GetAll(connectionFactory)
            .Where(p => p.Scope == "TeacherSpace")
            .ToDictionary(p => p.PermissionId, p => p.PermissionKey);

        HashSet<long> rolePermissionIds = RolePermission.GetAll(connectionFactory)
            .Where(rp => rp.RoleId == role.RoleId)
            .Select(rp => rp.PermissionId)
            .ToHashSet();

        foreach (long permissionId in rolePermissionIds)
        {
            if (permissionKeys.TryGetValue(permissionId, out string? key))
            {
                result.Add(key);
            }
        }

        List<SpaceMemberPermission> overrides = SpaceMemberPermission.GetAll(connectionFactory)
            .Where(p => p.SpaceMemberId == member.SpaceMemberId)
            .ToList();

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
    public bool HasTeacherSpacePermission(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        string permissionKey)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(permissionKey))
        {
            throw new ArgumentException("Permission key is required.", nameof(permissionKey));
        }

        SpaceMember? member = SpaceMember.GetById(connectionFactory, spaceMemberId);
        if (member is null || member.Status != "Active")
        {
            return false;
        }

        TeacherSpace? space = TeacherSpace.GetById(connectionFactory, member.TeacherSpaceId);
        if (space is null || space.Status != "Active")
        {
            return false;
        }

        return GetTeacherSpacePermissions(connectionFactory, spaceMemberId).Contains(permissionKey);
    }
}
