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
    public async Task<long> CreateRoleAsync(
        DatabaseConnectionFactory connectionFactory,
        string name,
        string scope,
        string? description,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        await EnsurePlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken);

        string cleanName = InputValidator.RequireText(name, nameof(name), 100);
        string cleanScope = InputValidator.RequireChoice(scope, AllowedScopes, nameof(scope));
        string? cleanDescription = InputValidator.OptionalText(description, nameof(description), 500);

        Role? duplicate = await Role.GetByScopeAndNameAsync(
            connectionFactory,
            cleanScope,
            cleanName,
            cancellationToken: cancellationToken);
        if (duplicate is not null)
        {
            throw new InvalidOperationException("A role with this name already exists in the selected scope.");
        }

        try
        {
            return await Role.InsertAsync(
                connectionFactory,
                new Role
                {
                    Name = cleanName,
                    Scope = cleanScope,
                    Description = cleanDescription,
                    IsActive = true
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "A role with this name already exists in the selected scope.",
                exception);
        }
    }

    public async Task<bool> SetRoleActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        bool isActive,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        await EnsurePlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken);

        Role? role = await Role.GetByIdAsync(connectionFactory, roleId, cancellationToken: cancellationToken);
        if (role is null)
        {
            return false;
        }

        role.IsActive = isActive;
        return await Role.UpdateAsync(connectionFactory, role, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Assigns one permission to a role when both belong to the same scope.
    /// </summary>
    public async Task<bool> AssignPermissionToRoleAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        long permissionId,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        await EnsurePlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken);

        Role? role = await Role.GetByIdAsync(connectionFactory, roleId, cancellationToken: cancellationToken);
        Permission? permission = await Permission.GetByIdAsync(connectionFactory, permissionId, cancellationToken: cancellationToken);
        if (role is null || permission is null)
        {
            throw new InvalidOperationException("The role or permission does not exist.");
        }

        if (role.Scope != permission.Scope)
        {
            throw new InvalidOperationException("A role can only receive permissions from the same scope.");
        }

        if (await RolePermission.GetByIdAsync(connectionFactory, roleId, permissionId, cancellationToken: cancellationToken) is not null)
        {
            return true;
        }

        try
        {
            return await RolePermission.InsertAsync(
                connectionFactory,
                new RolePermission { RoleId = roleId, PermissionId = permissionId }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            return true;
        }
    }

    public async Task<bool> RemovePermissionFromRoleAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        long permissionId,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        await EnsurePlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken);
        return await RolePermission.DeleteAsync(connectionFactory, roleId, permissionId, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Assigns an active Global role to a user account.
    /// TeacherSpace roles are assigned through SpaceMember.RoleId instead.
    /// </summary>
    public async Task<long> AssignGlobalRoleToAccountAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        long roleId,
        long assignedByPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        await EnsurePlatformAdminAsync(connectionFactory, assignedByPersonId, cancellationToken: cancellationToken);

        UserAccount? account = await UserAccount.GetByIdAsync(connectionFactory, userAccountId, cancellationToken: cancellationToken);
        if (account is null)
        {
            throw new InvalidOperationException("The user account does not exist.");
        }

        Role? role = await Role.GetByIdAsync(connectionFactory, roleId, cancellationToken: cancellationToken);
        if (role is null || !role.IsActive || role.Scope != "Global")
        {
            throw new InvalidOperationException("Only an active Global role can be assigned to a user account.");
        }

        if (await UserRole.ExistsAsync(connectionFactory, userAccountId, roleId, cancellationToken: cancellationToken))
        {
            throw new InvalidOperationException("The account already has this global role.");
        }

        try
        {
            return await UserRole.InsertAsync(
                connectionFactory,
                new UserRole
                {
                    UserAccountId = userAccountId,
                    RoleId = roleId,
                    AssignedByPersonId = assignedByPersonId
                }, cancellationToken: cancellationToken);
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException("The account already has this global role.", exception);
        }
    }

    public async Task<bool> RemoveGlobalRoleFromAccountAsync(
        DatabaseConnectionFactory connectionFactory,
        long userRoleId,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        await EnsurePlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken: cancellationToken);
        return await UserRole.DeleteAsync(connectionFactory, userRoleId, cancellationToken: cancellationToken);
    }

    public async Task<List<Role>> GetRolesAsync(DatabaseConnectionFactory connectionFactory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Role.GetAllAsync(connectionFactory, cancellationToken: cancellationToken);
    }

    public async Task<List<UserAccountLookupResult>> SearchAccountsAsync(
        DatabaseConnectionFactory connectionFactory,
        string search,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        if (string.IsNullOrWhiteSpace(search)) return new List<UserAccountLookupResult>();
        return await UserAccountLookupResult.SearchAsync(connectionFactory, search, cancellationToken);
    }

    public async Task<List<SpaceMember>> GetAccountMembershipsAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        UserAccount account = await UserAccount.GetByIdAsync(
            connectionFactory, userAccountId, cancellationToken: cancellationToken)
            ?? throw new KeyNotFoundException("User account not found.");
        return await SpaceMember.GetByPersonIdAsync(connectionFactory, account.PersonId, cancellationToken);
    }

    public async Task<List<Permission>> GetPermissionsAsync(DatabaseConnectionFactory connectionFactory, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Permission.GetAllAsync(connectionFactory, cancellationToken: cancellationToken);
    }

    public async Task<List<Permission>> GetRolePermissionsAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Permission.GetByRoleIdAsync(connectionFactory, roleId, cancellationToken: cancellationToken);
    }

    public async Task<List<Role>> GetGlobalRolesForAccountAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await Role.GetGlobalByUserAccountIdAsync(connectionFactory, userAccountId, cancellationToken: cancellationToken);
    }

    private async Task EnsurePlatformAdminAsync(DatabaseConnectionFactory connectionFactory, long personId, CancellationToken cancellationToken = default)
    {
        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, personId, cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can manage roles and permissions.");
        }
    }
}
