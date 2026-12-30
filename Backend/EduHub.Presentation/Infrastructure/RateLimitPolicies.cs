namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Named ASP.NET Core rate-limiting policy identifiers used across controllers.
/// </summary>
public static class RateLimitPolicies
{
    /// <summary>
    /// Strict per-IP limit for anonymous authentication endpoints (login, register, refresh, invite accept).
    /// </summary>
    public const string AuthByIp = "auth-ip";

    /// <summary>
    /// Very strict per-IP limit for OTP and password-reset endpoints to prevent email spam and code guessing.
    /// </summary>
    public const string OtpByIp = "otp-ip";
}
