namespace EduHub.Presentation.DTOs;

public record RegisterRequest(
    string FullName,
    string Phone,
    string? Email,
    string Password,
    string AccountType,
    byte? StudentStudyYearId = null);

public record CreateTeacherAccountRequest(
    string FullName,
    string Phone,
    string? Email,
    string Password,
    string? SubjectName = null,
    List<string>? Stages = null);

public record LoginRequest(string Phone, string Password);

public record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AccountResponse Account,
    List<string> GlobalRoles);

public record RegisterResponse(
    string Message,
    string Email,
    bool RequiresEmailVerification);

public record VerifyEmailRequest(string Email, string Code);

public record ResendVerificationRequest(string Email);

public record ForgotPasswordRequest(string Email);

public record ResetPasswordRequest(string Email, string Code, string NewPassword);

public record RefreshTokenRequest(string RefreshToken);

public record LogoutRequest(string RefreshToken);

public record AccountResponse(
    long UserAccountId,
    long PersonId,
    string LoginPhone,
    string? NormalizedEmail,
    string AccountType,
    string AccountStatus,
    DateTime CreatedAt,
    DateTime? LastLoginAt,
    string FullName = "");

public record UpdateProfileRequest(string FullName);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record ChangeAccountStatusRequest(string NewStatus);
