namespace EduHub.Presentation.DTOs;

public record RegisterRequest(
    string FullName,
    string Phone,
    string? Email,
    string Password,
    string AccountType,
    byte? StudentStudyYearId = null);

public record LoginRequest(string Phone, string Password);

public record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    string RefreshToken,
    DateTime RefreshTokenExpiresAtUtc,
    AccountResponse Account,
    List<string> GlobalRoles);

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
    DateTime? LastLoginAt);

public record UpdateProfileRequest(string FullName, string Phone, string? Email);

public record ChangePasswordRequest(string CurrentPassword, string NewPassword);

public record ChangeAccountStatusRequest(string NewStatus);
