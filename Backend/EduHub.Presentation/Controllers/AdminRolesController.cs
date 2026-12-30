using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/admin/roles")]
[Authorize]
public class AdminRolesController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly RoleManagementService _roleManagementService;
    private readonly ApiAccessHelper _accessHelper;

    public AdminRolesController(
        DatabaseConnectionFactory connectionFactory,
        RoleManagementService roleManagementService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _roleManagementService = roleManagementService;
        _accessHelper = accessHelper;
    }

    [HttpGet]
    public async Task<ActionResult<List<Role>>> GetRoles(CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _roleManagementService.GetRolesAsync(_connectionFactory, cancellationToken));
    }

    [HttpGet("accounts/lookup")]
    public async Task<ActionResult<List<UserAccountLookupResult>>> SearchAccounts(
        [FromQuery] string search,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _roleManagementService.SearchAccountsAsync(_connectionFactory, search, cancellationToken));
    }

    [HttpGet("accounts/{userAccountId:long}/memberships")]
    public async Task<ActionResult<List<SpaceMember>>> GetAccountMemberships(
        long userAccountId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _roleManagementService.GetAccountMembershipsAsync(
            _connectionFactory, userAccountId, cancellationToken));
    }

    [HttpPost]
    public async Task<IActionResult> CreateRole(
        [FromBody] CreateRoleRequest request,
        CancellationToken cancellationToken)
    {
        long roleId = await _roleManagementService.CreateRoleAsync(
            _connectionFactory,
            request.Name,
            request.Scope,
            request.Description,
            User.GetPersonId(),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { roleId });
    }

    [HttpPut("{roleId:long}/active")]
    public async Task<IActionResult> SetRoleActive(
        long roleId,
        [FromBody] SetRoleActiveRequest request,
        CancellationToken cancellationToken)
    {
        bool updated = await _roleManagementService.SetRoleActiveAsync(
            _connectionFactory,
            roleId,
            request.IsActive,
            User.GetPersonId(),
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Role not found." });
    }

    [HttpGet("/api/admin/permissions")]
    public async Task<ActionResult<List<Permission>>> GetPermissions(CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _roleManagementService.GetPermissionsAsync(_connectionFactory, cancellationToken));
    }

    [HttpGet("{roleId:long}/permissions")]
    public async Task<ActionResult<List<Permission>>> GetRolePermissions(long roleId, CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _roleManagementService.GetRolePermissionsAsync(_connectionFactory, roleId, cancellationToken));
    }

    [HttpPost("{roleId:long}/permissions/{permissionId:long}")]
    public async Task<IActionResult> AssignPermission(
        long roleId,
        long permissionId,
        CancellationToken cancellationToken)
    {
        bool assigned = await _roleManagementService.AssignPermissionToRoleAsync(
            _connectionFactory,
            roleId,
            permissionId,
            User.GetPersonId(),
            cancellationToken);

        return assigned ? NoContent() : BadRequest(new { error = "Permission could not be assigned." });
    }

    [HttpDelete("{roleId:long}/permissions/{permissionId:long}")]
    public async Task<IActionResult> RemovePermission(
        long roleId,
        long permissionId,
        CancellationToken cancellationToken)
    {
        bool removed = await _roleManagementService.RemovePermissionFromRoleAsync(
            _connectionFactory,
            roleId,
            permissionId,
            User.GetPersonId(),
            cancellationToken);

        return removed ? NoContent() : NotFound(new { error = "Role permission assignment not found." });
    }

    [HttpPost("assignments")]
    public async Task<IActionResult> AssignGlobalRole(
        [FromBody] AssignGlobalRoleRequest request,
        CancellationToken cancellationToken)
    {
        long userRoleId = await _roleManagementService.AssignGlobalRoleToAccountAsync(
            _connectionFactory,
            request.UserAccountId,
            request.RoleId,
            User.GetPersonId(),
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { userRoleId });
    }

    [HttpDelete("assignments/{userRoleId:long}")]
    public async Task<IActionResult> RemoveGlobalRole(long userRoleId, CancellationToken cancellationToken)
    {
        bool removed = await _roleManagementService.RemoveGlobalRoleFromAccountAsync(
            _connectionFactory,
            userRoleId,
            User.GetPersonId(),
            cancellationToken);

        return removed ? NoContent() : NotFound(new { error = "Global role assignment not found." });
    }

    [HttpGet("accounts/{userAccountId:long}")]
    public async Task<ActionResult<List<Role>>> GetGlobalRolesForAccount(
        long userAccountId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);
        return Ok(await _roleManagementService.GetGlobalRolesForAccountAsync(
            _connectionFactory,
            userAccountId,
            cancellationToken));
    }
}
