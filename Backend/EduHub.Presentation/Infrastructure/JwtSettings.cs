namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Settings used to sign and validate JWT bearer tokens.
/// Store SigningKey in User Secrets or environment variables, never in source control.
/// </summary>
public class JwtSettings
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "EduHub";

    public string Audience { get; set; } = "EduHub.Client";

    public string SigningKey { get; set; } = string.Empty;

    public int ExpiryMinutes { get; set; } = 15;

    public int RefreshTokenExpiryDays { get; set; } = 7;
}
