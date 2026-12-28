using System.Net;
using System.Net.Mail;
using Microsoft.Extensions.Options;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Sends transactional emails (OTP verification & password reset) using SMTP.
/// When SMTP is not configured in Development, logs the email content to the server console
/// so local testing works without exposing codes in HTTP responses.
/// </summary>
public class SmtpEmailSender
{
    private readonly EmailSettings _settings;
    private readonly IWebHostEnvironment _environment;
    private readonly ILogger<SmtpEmailSender> _logger;

    public SmtpEmailSender(
        IOptions<EmailSettings> options,
        IWebHostEnvironment environment,
        ILogger<SmtpEmailSender> logger)
    {
        _settings = options.Value;
        _environment = environment;
        _logger = logger;
    }

    public async Task SendAsync(
        string toEmail,
        string subject,
        string body,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(_settings.SmtpHost) ||
            string.IsNullOrWhiteSpace(_settings.FromAddress))
        {
            if (_environment.IsDevelopment())
            {
                _logger.LogWarning(
                    "[DEV EMAIL FALLBACK] SMTP not configured. To: {To} | Subject: {Subject} | Body: {Body}",
                    toEmail,
                    subject,
                    body);
                return;
            }

            throw new InvalidOperationException(
                "Email SMTP settings are not configured. Set Email:SmtpHost and Email:FromAddress.");
        }

        using MailMessage message = new MailMessage
        {
            From = new MailAddress(_settings.FromAddress, _settings.FromName),
            Subject = subject,
            Body = body,
            IsBodyHtml = false
        };
        message.To.Add(new MailAddress(toEmail));

        using SmtpClient client = new SmtpClient(_settings.SmtpHost, _settings.SmtpPort)
        {
            EnableSsl = _settings.EnableSsl,
            DeliveryMethod = SmtpDeliveryMethod.Network
        };

        if (!string.IsNullOrWhiteSpace(_settings.Username))
        {
            client.Credentials = new NetworkCredential(_settings.Username, _settings.Password);
        }

        await client.SendMailAsync(message, cancellationToken);
    }
}
