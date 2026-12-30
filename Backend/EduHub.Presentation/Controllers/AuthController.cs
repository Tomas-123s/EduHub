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
[Route("api/auth")]
public class AuthController : ControllerBase
{
    private readonly DatabaseConnectionFactory _connectionFactory;
    private readonly AccountService _accountService;
    private readonly AuthenticationService _authenticationService;
    private readonly RoleManagementService _roleManagementService;
    private readonly RefreshTokenService _refreshTokenService;
    private readonly EmailVerificationService _emailVerificationService;
    private readonly SmtpEmailSender _emailSender;
    private readonly PasswordService _passwordService;
    private readonly JwtTokenService _jwtTokenService;
    private readonly JwtSettings _jwtSettings;
    private readonly ApiAccessHelper _accessHelper;
    private readonly TeacherTeachingProfileService _teachingProfileService;
    private readonly LoginLockoutService _loginLockoutService;
    private readonly AuditLogger _auditLogger;

    public AuthController(
        DatabaseConnectionFactory connectionFactory,
        AccountService accountService,
        AuthenticationService authenticationService,
        RoleManagementService roleManagementService,
        RefreshTokenService refreshTokenService,
        EmailVerificationService emailVerificationService,
        SmtpEmailSender emailSender,
        PasswordService passwordService,
        JwtTokenService jwtTokenService,
        IOptions<JwtSettings> jwtOptions,
        ApiAccessHelper accessHelper,
        TeacherTeachingProfileService teachingProfileService,
        LoginLockoutService loginLockoutService,
        AuditLogger auditLogger)
    {
        _connectionFactory = connectionFactory;
        _accountService = accountService;
        _authenticationService = authenticationService;
        _roleManagementService = roleManagementService;
        _refreshTokenService = refreshTokenService;
        _emailVerificationService = emailVerificationService;
        _emailSender = emailSender;
        _passwordService = passwordService;
        _jwtTokenService = jwtTokenService;
        _jwtSettings = jwtOptions.Value;
        _accessHelper = accessHelper;
        _teachingProfileService = teachingProfileService;
        _loginLockoutService = loginLockoutService;
        _auditLogger = auditLogger;
    }

    [HttpPost("register")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.AuthByIp)]
    public async Task<ActionResult<RegisterResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        if (!string.Equals(request.AccountType?.Trim(), "Student", StringComparison.Ordinal))
        {
            return StatusCode(
                StatusCodes.Status403Forbidden,
                new { error = "Public registration is restricted to Student accounts only." });
        }

        if (string.IsNullOrWhiteSpace(request.Email))
        {
            return BadRequest(new { error = "Email is required to verify your account." });
        }

        UserAccount account = await _accountService.RegisterAsync(
            _connectionFactory,
            request.FullName,
            request.Phone,
            request.Email,
            request.Password,
            "Student",
            request.StudentStudyYearId,
            cancellationToken);

        // Keep the account Pending until the user verifies their email OTP.
        await _accountService.ChangeStatusAsync(
            _connectionFactory,
            account.UserAccountId,
            "Pending",
            cancellationToken);

        string normalizedEmail = account.NormalizedEmail!;
        string code = await _emailVerificationService.CreateCodeAsync(
            _connectionFactory,
            account.UserAccountId,
            EmailVerificationService.PurposeEmailVerification,
            expiryMinutes: 10,
            cancellationToken);

        await _emailSender.SendAsync(
            normalizedEmail,
            "كود تفعيل حسابك في EduHub",
            $"مرحبًا بك في EduHub!\n\nكود تفعيل حسابك هو: {code}\n\nالكود صالح لمدة 10 دقائق.",
            cancellationToken);

        await _auditLogger.LogAsync(HttpContext, "register_student", "succeeded", account.PersonId.ToString(), normalizedEmail);

        return StatusCode(
            StatusCodes.Status201Created,
            new RegisterResponse(
                "تم إرسال كود التحقق إلى بريدك الإلكتروني.",
                normalizedEmail,
                RequiresEmailVerification: true));
    }

    [HttpPost("verify-email")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.OtpByIp)]
    public async Task<ActionResult<AuthResponse>> VerifyEmail(
        [FromBody] VerifyEmailRequest request,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalizedEmail.Length == 0)
        {
            return BadRequest(new { error = "Email is required." });
        }

        UserAccount? account = await UserAccount.GetByNormalizedEmailAsync(
            _connectionFactory,
            normalizedEmail,
            cancellationToken);

        if (account is null || account.AccountStatus != "Pending")
        {
            return BadRequest(new { error = "Invalid or expired verification code." });
        }

        bool valid = await _emailVerificationService.VerifyAndConsumeAsync(
            _connectionFactory,
            account.UserAccountId,
            EmailVerificationService.PurposeEmailVerification,
            request.Code,
            cancellationToken);

        if (!valid)
        {
            return BadRequest(new { error = "Invalid or expired verification code." });
        }

        await _accountService.ChangeStatusAsync(
            _connectionFactory,
            account.UserAccountId,
            "Active",
            cancellationToken);

        account.AccountStatus = "Active";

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
            await ToAccountResponseAsync(account, cancellationToken),
            globalRoles.Select(r => r.Name).ToList()));
    }

    [HttpPost("resend-verification")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.OtpByIp)]
    public async Task<IActionResult> ResendVerification(
        [FromBody] ResendVerificationRequest request,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalizedEmail.Length > 0)
        {
            UserAccount? account = await UserAccount.GetByNormalizedEmailAsync(
                _connectionFactory,
                normalizedEmail,
                cancellationToken);

            if (account is not null && account.AccountStatus == "Pending")
            {
                string code = await _emailVerificationService.CreateCodeAsync(
                    _connectionFactory,
                    account.UserAccountId,
                    EmailVerificationService.PurposeEmailVerification,
                    expiryMinutes: 10,
                    cancellationToken);

                await _emailSender.SendAsync(
                    normalizedEmail,
                    "إعادة إرسال كود تفعيل حسابك في EduHub",
                    $"كود تفعيل حسابك الجديد هو: {code}\n\nالكود صالح لمدة 10 دقائق.",
                    cancellationToken);
            }
        }

        return Ok(new { message = "إذا كان البريد مسجلاً وبانتظار التفعيل فسيصلك كود جديد." });
    }

    [HttpPost("forgot-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.OtpByIp)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] ForgotPasswordRequest request,
        CancellationToken cancellationToken)
    {
        string normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalizedEmail.Length > 0)
        {
            UserAccount? account = await UserAccount.GetByNormalizedEmailAsync(
                _connectionFactory,
                normalizedEmail,
                cancellationToken);

            if (account is not null && account.AccountStatus == "Active")
            {
                string code = await _emailVerificationService.CreateCodeAsync(
                    _connectionFactory,
                    account.UserAccountId,
                    EmailVerificationService.PurposePasswordReset,
                    expiryMinutes: 10,
                    cancellationToken);

                await _emailSender.SendAsync(
                    normalizedEmail,
                    "كود إعادة تعيين كلمة المرور — EduHub",
                    $"تلقينا طلبًا لإعادة تعيين كلمة المرور.\n\nكود التحقق هو: {code}\n\nالكود صالح لمدة 10 دقائق. إذا لم تطلب ذلك تجاهل الرسالة.",
                    cancellationToken);
            }
        }

        return Ok(new { message = "إذا كان البريد الإلكتروني مسجلاً فسيصلك كود إعادة التعيين." });
    }

    [HttpPost("reset-password")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.OtpByIp)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrEmpty(request.NewPassword))
        {
            return BadRequest(new { error = "New password is required." });
        }

        string normalizedEmail = request.Email?.Trim().ToLowerInvariant() ?? string.Empty;
        if (normalizedEmail.Length == 0)
        {
            return BadRequest(new { error = "Email is required." });
        }

        UserAccount? account = await UserAccount.GetByNormalizedEmailAsync(
            _connectionFactory,
            normalizedEmail,
            cancellationToken);

        if (account is null || account.AccountStatus != "Active")
        {
            return BadRequest(new { error = "Invalid or expired reset code." });
        }

        bool valid = await _emailVerificationService.VerifyAndConsumeAsync(
            _connectionFactory,
            account.UserAccountId,
            EmailVerificationService.PurposePasswordReset,
            request.Code,
            cancellationToken);

        if (!valid)
        {
            return BadRequest(new { error = "Invalid or expired reset code." });
        }

        string newHash = _passwordService.HashPassword(account, request.NewPassword);
        await UserAccount.UpdatePasswordHashAsync(
            _connectionFactory,
            account.UserAccountId,
            newHash,
            cancellationToken);

        _loginLockoutService.Reset(account.LoginPhone);
        await _auditLogger.LogAsync(HttpContext, "password_reset", "succeeded", account.PersonId.ToString(), normalizedEmail);

        return Ok(new { message = "تم تغيير كلمة المرور بنجاح. يمكنك تسجيل الدخول الآن." });
    }

    [HttpPost("admin/teachers")]
    [Authorize]
    public async Task<ActionResult<AccountResponse>> CreateTeacherAccount(
        [FromBody] CreateTeacherAccountRequest request,
        CancellationToken cancellationToken)
    {
        await _accessHelper.EnsurePlatformAdminAsync(_connectionFactory, User.GetPersonId(), cancellationToken);

        if (string.IsNullOrWhiteSpace(request.SubjectName) || request.Stages is null || request.Stages.Count == 0)
        {
            return BadRequest(new { error = "يجب اختيار المادة ومرحلة دراسية واحدة على الأقل عند إنشاء حساب المعلم." });
        }

        UserAccount account = await _accountService.RegisterAsync(
            _connectionFactory,
            request.FullName,
            request.Phone,
            request.Email,
            request.Password,
            "Teacher",
            studentStudyYearId: null,
            cancellationToken);

        await _teachingProfileService.SaveAsync(
            _connectionFactory,
            account.PersonId,
            request.SubjectName,
            request.Stages,
            cancellationToken);

        await _auditLogger.LogAsync(
            HttpContext,
            "admin_created_teacher",
            "succeeded",
            target: $"person:{account.PersonId}",
            details: $"subject={request.SubjectName}");

        return StatusCode(StatusCodes.Status201Created, await ToAccountResponseAsync(account, cancellationToken));
    }

    [HttpPost("login")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.AuthByIp)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        if (_loginLockoutService.IsLockedOut(request.Phone))
        {
            await _auditLogger.LogAsync(HttpContext, "login", "locked_out", target: request.Phone?.Trim());
            return StatusCode(
                StatusCodes.Status429TooManyRequests,
                new { error = "تم إيقاف محاولات الدخول مؤقتًا لهذا الحساب. حاول مرة أخرى بعد قليل." });
        }

        UserAccount? account = await _authenticationService.LoginAsync(
            _connectionFactory,
            request.Phone,
            request.Password,
            cancellationToken);

        if (account is null)
        {
            bool lockedNow = _loginLockoutService.RecordFailure(request.Phone);
            await _auditLogger.LogAsync(
                HttpContext,
                "login",
                lockedNow ? "locked_out" : "failed",
                target: request.Phone?.Trim());

            if (lockedNow)
            {
                return StatusCode(
                    StatusCodes.Status429TooManyRequests,
                    new { error = "تم إيقاف محاولات الدخول مؤقتًا لهذا الحساب. حاول مرة أخرى بعد قليل." });
            }

            return Unauthorized(new { error = "Invalid phone number or password." });
        }

        _loginLockoutService.Reset(request.Phone);
        await _auditLogger.LogAsync(HttpContext, "login", "succeeded", actorPersonId: account.PersonId.ToString(), target: account.LoginPhone);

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
            await ToAccountResponseAsync(account, cancellationToken),
            globalRoles.Select(r => r.Name).ToList()));
    }

    [HttpPost("refresh")]
    [AllowAnonymous]
    [EnableRateLimiting(RateLimitPolicies.AuthByIp)]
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
            await ToAccountResponseAsync(account, cancellationToken),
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

        return Ok(await ToAccountResponseAsync(account, cancellationToken));
    }

    [HttpPut("me")]
    [Authorize]
    public async Task<IActionResult> UpdateProfile(
        [FromBody] UpdateProfileRequest request,
        CancellationToken cancellationToken)
    {
        long personId = User.GetPersonId();
        bool updated = await _accountService.UpdatePersonNameAsync(
            _connectionFactory,
            personId,
            request.FullName,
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

    private async Task<AccountResponse> ToAccountResponseAsync(UserAccount account, CancellationToken cancellationToken)
    {
        Person? person = await Person.GetByIdAsync(_connectionFactory, account.PersonId, cancellationToken: cancellationToken);
        return new AccountResponse(
            account.UserAccountId,
            account.PersonId,
            account.LoginPhone,
            account.NormalizedEmail,
            account.AccountType,
            account.AccountStatus,
            account.CreatedAt,
            account.LastLoginAt,
            person?.FullName ?? string.Empty);
    }
}
