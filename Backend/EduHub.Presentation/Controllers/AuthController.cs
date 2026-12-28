using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly AccountService _accountService;
    private readonly AuthenticationService _authenticationService;
    private readonly RoleManagementService _roleManagementService;
    private readonly RefreshTokenService _refreshTokenService;
    private readonly JwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ApiAccessHelper _accessHelper;

    public AuthController(
        DatabaseConnectionFactory connectionFactory,
        AccountService accountService,
        AuthenticationService authenticationService,
        RoleManagementService roleManagementService,
        RefreshTokenService refreshTokenService,
        JwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtOptions,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _accountService = accountService;
        _authenticationService = authenticationService;
        _roleManagementService = roleManagementService;
        _refreshTokenService = refreshTokenService;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtOptions.Value;
        _accessHelper = accessHelper;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        UserAccount account = await _accountService.RegisterAsync(
            _connectionFactory,
            request.FullName,
            request.Phone,
            request.Email,
            request.Password,
            request.AccountType,
            request.StudentStudyYearId,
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
                ToAccountResponse(account),
                globalRoles.Select(r => r.Name).ToList()));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        UserAccount? account = await _authenticationService.LoginAsync(
            _connectionFactory,
            request.Phone,
            request.Password,
            cancellationToken);

        if (account is null)
        {
            return Unauthorized(new { error = "Invalid phone number or password." });
        }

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

        return Ok(new AuthResponse(
            accessToken,
            accessExpiresAtUtc,
            refreshToken,
            refreshExpiresAtUtc,
            ToAccountResponse(account),
            globalRoles.Select(r => r.Name).ToList()));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    public async Task<ActionResult<AuthResponse>> Refresh(
        [FromBody] RefreshTokenRequest request,
        CancellationToken cancellationToken)
    {
        var rotated = await _refreshTokenService.RotateAsync(
            _connectionFactory,
            request.RefreshToken,
            _jwtSettings.RefreshTokenExpiryDays,
            cancellationToken);

        if (rotated is null)
        {
            return Unauthorized(new { error = "Invalid or expired refresh token." });
        }

        (UserAccount account, string newRefreshToken, DateTime newRefreshExpiresAtUtc) = rotated.Value;

        List<Role> globalRoles = await _roleManagementService.GetGlobalRolesForAccountAsync(
            _connectionFactory,
            account.UserAccountId,
            cancellationToken);

        (string accessToken, DateTime accessExpiresAtUtc) = _jwtTokenService.CreateToken(account, globalRoles);

        return Ok(new AuthResponse(
            accessToken,
            accessExpiresAtUtc,
            newRefreshToken,
            newRefreshExpiresAtUtc,
            ToAccountResponse(account),
            globalRoles.Select(r => r.Name).ToList()));
    }

    [HttpPost("logout")]
    [AllowAnonymous]
    public async Task<IActionResult> Logout(
        [FromBody] LogoutRequest request,
        CancellationToken cancellationToken)
    {
        await _refreshTokenService.RevokeAsync(
            _connectionFactory,
            request.RefreshToken,
            cancellationToken);

        return NoContent();
    }

    [HttpGet("me")]
    [Authorize]
    public async Task<ActionResult<AccountResponse>> GetMe(CancellationToken cancellationToken)
    {
        long personId = User.GetPersonId();
        UserAccount? account = await _accountService.GetAccountByPersonIdAsync(
            _connectionFactory,
            personId,
            cancellationToken);

        if (account is null)
        {
            return NotFound(new { error = "Account not found." });
        }

        return Ok(ToAccountResponse(account));
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        long personId = User.GetPersonId();
        bool updated = await _accountService.UpdatePersonAsync(
            _connectionFactory,
            personId,
            request.FullName,
            request.Phone,
            request.Email,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Person not found." });
    }

    [HttpPost("change-password")]
    [Authorize]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        long userAccountId = User.GetUserAccountId();
        bool updated = await _accountService.ChangePasswordAsync(
            _connectionFactory,
            userAccountId,
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Account not found." });
    }

    [HttpPut("accounts/{userAccountId:long}/status")]
    [Authorize]
    public async Task<IActionResult> ChangeAccountStatus(
        long userAccountId,
        [FromBody] ChangeAccountStatusRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        bool updated = await _accountService.ChangeStatusAsync(
            _connectionFactory,
            userAccountId,
            request.NewStatus,
            cancellationToken);

        return updated ? NoContent() : NotFound(new { error = "Account not found." });
    }

    private static AccountResponse ToAccountResponse(UserAccount account)
    {
        return new AccountResponse(
            account.UserAccountId,
            account.PersonId,
            account.LoginPhone,
            account.NormalizedEmail,
            account.AccountType,
            account.AccountStatus,
            account.CreatedAt,
            account.LastLoginAt);
    }
}
