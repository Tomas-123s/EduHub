using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Manages role definitions, role permissions, and global platform role assignments.
/// TeacherSpace membership roles are managed by SpaceMembershipService.
/// Role rows are deactivated instead of deleted to preserve assignments.
/// </summary>
public class RoleManagementService
{
    private static readonly string[] AllowedScopes = { "Global", "TeacherSpace" };

    private readonly AuthorizationService _authorizationService;

    public RoleManagementService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    /// <summary>
    /// Creates a new role in the given scope. Only PlatformAdmin can create roles.
    /// </summary>
    public long CreateRole(
        DatabaseConnectionFactory connectionFactory,
        string name,
        string scope,
        string? description,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        EnsurePlatformAdmin(connectionFactory, actorPersonId);

        string cleanName = ValidateName(name);
        ValidateScope(scope);

        if (string.IsNullOrWhiteSpace(description) == false && description.Length > 500)
        {
            throw new ArgumentException("Role description must be 500 characters or fewer.", nameof(description));
        }

        bool duplicate = Role.GetAll(connectionFactory).Any(role =>
            role.Scope == scope &&
            string.Equals(role.Name, cleanName, StringComparison.OrdinalIgnoreCase));
        if (duplicate)
        {
            throw new InvalidOperationException("A role with this name already exists in the selected scope.");
        }

        return Role.Insert(
            connectionFactory,
            new Role
            {
                Name = cleanName,
                Scope = scope,
                Description = string.IsNullOrWhiteSpace(description) ? null : description.Trim(),
                IsActive = true
            });
    }

    public bool SetRoleActive(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        bool isActive,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        EnsurePlatformAdmin(connectionFactory, actorPersonId);

        Role? role = Role.GetById(connectionFactory, roleId);
        if (role is null)
        {
            return false;
        }

        role.IsActive = isActive;
        return Role.Update(connectionFactory, role);
    }

    /// <summary>
    /// Assigns one permission to a role when both belong to the same scope.
    /// </summary>
    public bool AssignPermissionToRole(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        long permissionId,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        EnsurePlatformAdmin(connectionFactory, actorPersonId);

        Role? role = Role.GetById(connectionFactory, roleId);
        Permission? permission = Permission.GetById(connectionFactory, permissionId);
        if (role is null || permission is null)
        {
            throw new InvalidOperationException("The role or permission does not exist.");
        }

        if (role.Scope != permission.Scope)
        {
            throw new InvalidOperationException("A role can only receive permissions from the same scope.");
        }

        if (RolePermission.GetById(connectionFactory, roleId, permissionId) is not null)
        {
            return true;
        }

        return RolePermission.Insert(
            connectionFactory,
            new RolePermission { RoleId = roleId, PermissionId = permissionId });
    }

    public bool RemovePermissionFromRole(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        long permissionId,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        EnsurePlatformAdmin(connectionFactory, actorPersonId);
        return RolePermission.Delete(connectionFactory, roleId, permissionId);
    }

    /// <summary>
    /// Assigns an active Global role to a user account.
    /// TeacherSpace roles are assigned through SpaceMember.RoleId instead.
    /// </summary>
    public long AssignGlobalRoleToAccount(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        long roleId,
        long assignedByPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        EnsurePlatformAdmin(connectionFactory, assignedByPersonId);

        UserAccount? account = UserAccount.GetById(connectionFactory, userAccountId);
        if (account is null)
        {
            throw new InvalidOperationException("The user account does not exist.");
        }

        Role? role = Role.GetById(connectionFactory, roleId);
        if (role is null || !role.IsActive || role.Scope != "Global")
        {
            throw new InvalidOperationException("Only an active Global role can be assigned to a user account.");
        }

        bool exists = UserRole.GetAll(connectionFactory).Any(userRole =>
            userRole.UserAccountId == userAccountId && userRole.RoleId == roleId);
        if (exists)
        {
            throw new InvalidOperationException("The account already has this global role.");
        }

        return UserRole.Insert(
            connectionFactory,
            new UserRole
            {
                UserAccountId = userAccountId,
                RoleId = roleId,
                AssignedByPersonId = assignedByPersonId
            });
    }

    public bool RemoveGlobalRoleFromAccount(
        DatabaseConnectionFactory connectionFactory,
        long userRoleId,
        long actorPersonId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        EnsurePlatformAdmin(connectionFactory, actorPersonId);
        return UserRole.Delete(connectionFactory, userRoleId);
    }

    public List<Role> GetRoles(DatabaseConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Role.GetAll(connectionFactory);
    }

    public List<Permission> GetPermissions(DatabaseConnectionFactory connectionFactory)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return Permission.GetAll(connectionFactory);
    }

    public List<Permission> GetRolePermissions(
        DatabaseConnectionFactory connectionFactory,
        long roleId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        HashSet<long> permissionIds = RolePermission.GetAll(connectionFactory)
            .Where(item => item.RoleId == roleId)
            .Select(item => item.PermissionId)
            .ToHashSet();

        return Permission.GetAll(connectionFactory)
            .Where(permission => permissionIds.Contains(permission.PermissionId))
            .ToList();
    }

    public List<Role> GetGlobalRolesForAccount(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        HashSet<long> roleIds = UserRole.GetAll(connectionFactory)
            .Where(item => item.UserAccountId == userAccountId)
            .Select(item => item.RoleId)
            .ToHashSet();

        return Role.GetAll(connectionFactory)
            .Where(role => roleIds.Contains(role.RoleId) && role.Scope == "Global")
            .ToList();
    }

    private void EnsurePlatformAdmin(DatabaseConnectionFactory connectionFactory, long personId)
    {
        if (!_authorizationService.IsPlatformAdmin(connectionFactory, personId))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can manage roles and permissions.");
        }
    }

    private static string ValidateName(string? name)
    {
        string clean = name?.Trim() ?? string.Empty;
        if (clean.Length == 0 || clean.Length > 100)
        {
            throw new ArgumentException("Role name is required and must be 100 characters or fewer.", nameof(name));
        }

        return clean;
    }

    private static void ValidateScope(string scope)
    {
        if (!AllowedScopes.Contains(scope))
        {
            throw new ArgumentException("Role scope must be Global or TeacherSpace.", nameof(scope));
        }
    }
}
