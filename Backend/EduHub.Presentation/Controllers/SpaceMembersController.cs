using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/teacher-spaces/{teacherSpaceId:long}/members")]
[Authorize]
public class SpaceMembersController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly SpaceMembershipService _membershipService;
    private readonly AccountService _accountService;
    private readonly ApiAccessHelper _accessHelper;

    public SpaceMembersController(
        DatabaseConnectionFactory connectionFactory,
        SpaceMembershipService membershipService,
        AccountService accountService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _membershipService = membershipService;
        _accountService = accountService;
        _accessHelper = accessHelper;
    }

    [HttpGet]
    public async Task<ActionResult<List<SpaceMember>>> GetMembers(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);
        return Ok(await _membershipService.GetMembersAsync(_connectionFactory, teacherSpaceId, cancellationToken));
    }

    [HttpGet("lookup-students")]
    public async Task<ActionResult<List<PersonLookupResult>>> SearchAvailableStudents(
        long teacherSpaceId,
        [FromQuery] string search,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);

        return Ok(await _membershipService.SearchAvailableStudentsAsync(
            _connectionFactory, teacherSpaceId, search, cancellationToken));
    }

    [HttpGet("roles")]
    public async Task<ActionResult<List<Role>>> GetAvailableRoles(
        long teacherSpaceId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);

        return Ok(await _membershipService.GetAvailableMemberRolesAsync(_connectionFactory, cancellationToken));
    }

    [HttpGet("{spaceMemberId:long}/permissions")]
    public async Task<ActionResult<List<MemberPermissionStatus>>> GetMemberPermissionStatuses(
        long teacherSpaceId,
        long spaceMemberId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(
            _connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);

        return Ok(await _membershipService.GetMemberPermissionStatusesAsync(
            _connectionFactory, teacherSpaceId, spaceMemberId, cancellationToken));
    }

    [HttpGet("active/{personId:long}")]
    public async Task<ActionResult<SpaceMember>> GetActiveMembership(
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        if (actorPersonId != personId)
        {
            await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, actorPersonId, cancellationToken);
        }

        SpaceMember? member = await _membershipService.GetActiveMembershipAsync(
            _connectionFactory,
            teacherSpaceId,
            personId,
            cancellationToken);

        return member is null ? NotFound(new { error = "Active membership not found." }) : Ok(member);
    }

    [HttpPost]
    public async Task<IActionResult> AddMember(
        long teacherSpaceId,
        [FromBody] AddSpaceMemberRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);

        long memberId = await _membershipService.AddMemberAsync(
            _connectionFactory,
            teacherSpaceId,
            request.PersonId,
            request.RoleId,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new { spaceMemberId = memberId });
    }

    [HttpPost("assistant")]
    public async Task<IActionResult> CreateAssistantMember(
        long teacherSpaceId,
        [FromBody] CreateAssistantMemberRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);

        Role? assistantRole = await Role.GetByScopeAndNameAsync(
            _connectionFactory,
            "TeacherSpace",
            "Assistant",
            cancellationToken);

        if (assistantRole is null || !assistantRole.IsActive)
        {
            return BadRequest(new { error = "The TeacherSpace Assistant role is not configured." });
        }

        UserAccount account = await _accountService.RegisterAsync(
            _connectionFactory,
            request.FullName,
            request.Phone,
            request.Email,
            request.Password,
            "Assistant",
            studentStudyYearId: null,
            cancellationToken);

        long memberId = await _membershipService.AddMemberAsync(
            _connectionFactory,
            teacherSpaceId,
            account.PersonId,
            assistantRole.RoleId,
            cancellationToken);

        return StatusCode(StatusCodes.Status201Created, new
        {
            spaceMemberId = memberId,
            userAccountId = account.UserAccountId,
            personId = account.PersonId,
            loginPhone = account.LoginPhone
        });
    }

    [HttpPost("{spaceMemberId:long}/end")]
    public async Task<IActionResult> EndMembership(
        long teacherSpaceId,
        long spaceMemberId,
        [FromBody] EndSpaceMemberRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpacePermissionAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), SpacePermissions.MembersManage, cancellationToken);

        bool ended = await _membershipService.EndMembershipAsync(
            _connectionFactory,
            spaceMemberId,
            request.NewStatus,
            cancellationToken);

        return ended ? NoContent() : NotFound(new { error = "Space member not found." });
    }

    [HttpPost("{spaceMemberId:long}/permissions")]
    public async Task<IActionResult> SetPermissionOverride(
        long teacherSpaceId,
        long spaceMemberId,
        [FromBody] SetPermissionOverrideRequest request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, actorPersonId, cancellationToken);

        bool saved = await _membershipService.SetPermissionOverrideAsync(
            _connectionFactory,
            spaceMemberId,
            request.PermissionId,
            request.Effect,
            actorPersonId,
            cancellationToken);

        return saved ? NoContent() : NotFound(new { error = "Space member not found." });
    }

    [HttpDelete("{spaceMemberId:long}/permissions/{spaceMemberPermissionId:long}")]
    public async Task<IActionResult> RemovePermissionOverride(
        long teacherSpaceId,
        long spaceMemberId,
        long spaceMemberPermissionId,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, User.GetPersonId(), cancellationToken);

        bool removed = await _membershipService.RemovePermissionOverrideAsync(
            _connectionFactory,
            spaceMemberPermissionId,
            cancellationToken);

        return removed ? NoContent() : NotFound(new { error = "Permission override not found." });
    }
}
