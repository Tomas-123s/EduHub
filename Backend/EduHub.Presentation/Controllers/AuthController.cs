using EduHub.Business;
using EduHub.Data;
using EduHub.Data.Models;
using EduHub.Presentation.DTOs;
using EduHub.Presentation.Infrastructure;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace EduHub.Presentation.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly AccountService _accountService;
    private readonly AuthenticationService _authenticationService;
    private readonly RoleManagementService _roleManagementService;
    private readonly JwtTokenService _jwtTokenService;
    private readonly ApiAccessHelper _accessHelper;

    public AuthController(
        DatabaseConnectionFactory connectionFactory,
        AccountService accountService,
        AuthenticationService authenticationService,
        RoleManagementService roleManagementService,
        JwtTokenService jwtTokenService,
        ApiAccessHelper accessHelper)
    {
        _connectionFactory = connectionFactory;
        _accountService = accountService;
        _authenticationService = authenticationService;
        _roleManagementService = roleManagementService;
        _jwtTokenService = jwtTokenService;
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

        (string token, DateTime expiresAtUtc) = _jwtTokenService.CreateToken(account, globalRoles);

        return StatusCode(
            StatusCodes.Status201Created,
            new AuthResponse(
                token,
                expiresAtUtc,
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

        (string token, DateTime expiresAtUtc) = _jwtTokenService.CreateToken(account, globalRoles);

        return Ok(new AuthResponse(
            token,
            expiresAtUtc,
            ToAccountResponse(account),
            globalRoles.Select(r => r.Name).ToList()));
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
