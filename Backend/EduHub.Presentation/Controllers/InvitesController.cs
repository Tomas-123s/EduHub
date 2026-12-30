using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Options;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/invites")]
public class InvitesController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly AccountInvitationService _invitationService;
    private readonly RoleManagementService _roleManagementService;
    private readonly RefreshTokenService _refreshTokenService;
    private readonly JwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ApiAccessHelper _accessHelper;

    public InvitesController(
        DatabaseConnectionFactory connectionFactory,
        AccountInvitationService invitationService,
        RoleManagementService roleManagementService,
        RefreshTokenService refreshTokenService,
        JwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtOptions,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _invitationService = invitationService;
        _roleManagementService = roleManagementService;
        _refreshTokenService = refreshTokenService;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtOptions.Value;
        _accessHelper = accessHelper;
    }

    [HttpPost("teacher")]
    [Authorize]
    public async Task<ActionResult<InviteCreatedResponse>> CreateTeacherInvite(
        [FromBody] CreateInviteRequest? request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, actorPersonId, cancellationToken);

        (string token, DateTime expiresAtUtc) = await _invitationService.CreateTeacherInviteAsync(
            _connectionFactory,
            actorPersonId,
            request?.ExpiryHours ?? 72,
            cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            new InviteCreatedResponse(token, $"/invite/{token}", "Teacher", expiresAtUtc));
    }

    [HttpPost("assistant/{teacherSpaceId:long}")]
    [Authorize]
    public async Task<ActionResult<InviteCreatedResponse>> CreateAssistantInvite(
        long teacherSpaceId,
        [FromBody] CreateInviteRequest? request,
        CancellationToken cancellationToken)
    {
        long actorPersonId = User.GetPersonId();
        await _accessHelper.EnsureSpaceOwnerOrAdminAsync(_connectionFactory, teacherSpaceId, actorPersonId, cancellationToken);

        (string token, DateTime expiresAtUtc) = await _invitationService.CreateAssistantInviteAsync(
            _connectionFactory,
            teacherSpaceId,
            actorPersonId,
            request?.ExpiryHours ?? 72,
            cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            new InviteCreatedResponse(token, $"/invite/{token}", "Assistant", expiresAtUtc));
    }

    [HttpGet("{token}")]
    [AllowAnonymous]
    public async Task<ActionResult<InviteInfoResponse>> GetInviteInfo(
        string token,
        CancellationToken cancellationToken)
    {
        var validated = await _invitationService.ValidateAsync(_connectionFactory, token, cancellationToken);
        if (validated is null)
        {
            return NotFound(new { error = "رابط الدعوة غير صالح أو منتهي الصلاحية أو مستخدم بالفعل." });
        }

        return Ok(new InviteInfoResponse(
            validated.Value.Invitation.AccountType,
            validated.Value.TeacherSpaceName,
            validated.Value.Invitation.ExpiresAt));
    }

    [HttpPost("accept")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.AuthByIp)]
    public async Task<ActionResult<AuthResponse>> AcceptInvite(
        [FromBody] AcceptInviteRequest request,
        CancellationToken cancellationToken)
    {
        UserAccount account = await _invitationService.AcceptInviteAsync(
            _connectionFactory,
            request.Token,
            request.FullName,
            request.Phone,
            request.Email,
            request.Password,
            request.SubjectName,
            request.Stages,
            cancellationToken);

        List<Role> globalRoles = await _roleManagementService.GetGlobalRolesForAccountAsync(
            _connectionFactory,
            account.UserAccountId,
            cancellationToken);

        (string accessToken, DateTime accessExpiresAtUtc) = _jwtTokenService.CreateToken(account, globalRoles);
        (string refreshToken, DateTime refreshExpiresAtUtc) = await _refreshTokenService.IssueAsync(
            _connectionFactory,
            account.UserAccountId,
            _jwtSettings.RefreshTokenExpiryDays,
            cancellationToken);

        return StatusCode(
            StatusCodes.Status201Created,
            new AuthResponse(
                accessToken,
                accessExpiresAtUtc,
                refreshToken,
                refreshExpiresAtUtc,
                new AccountResponse(
                    account.UserAccountId,
                    account.PersonId,
                    account.LoginPhone,
                    account.NormalizedEmail,
                    account.AccountType,
                    account.AccountStatus,
                    account.CreatedAt,
                    account.LastLoginAt),
                globalRoles.Select(r => r.Name).ToList()));
    }
}
