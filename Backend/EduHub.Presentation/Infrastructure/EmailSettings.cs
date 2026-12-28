namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// SMTP settings for sending verification and password-reset emails.
/// Store Password in User Secrets or environment variables, never in source control.
/// </summary>
public class EmailSettings
{
    public const string SectionName = "Email";

    public string SmtpHost { get; set; } = string.Empty;

    public int SmtpPort { get; set; } = 587;

    public bool EnableSsl { get; set; } = true;

    public string Username { get; set; } = string.Empty;

    public string Password { get; set; } = string.Empty;

    public string FromAddress { get; set; } = string.Empty;

    public string FromName { get; set; } = "EduHub";
}
