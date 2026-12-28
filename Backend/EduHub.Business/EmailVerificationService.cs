using System.Security.Cryptography;
using System.Text;
using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Generates, stores (as SHA-256 hash), and verifies 6-digit OTP codes
/// for email verification and password reset.
/// </summary>
public class EmailVerificationService
{
    public const string PurposeEmailVerification = "EmailVerification";
    public const string PurposePasswordReset = "PasswordReset";
    private const int MaxAttempts = 5;

    public async Task<string> CreateCodeAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string purpose,
        int expiryMinutes = 10,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (purpose != PurposeEmailVerification && purpose != PurposePasswordReset)
        {
            throw new ArgumentException("Invalid verification purpose.", nameof(purpose));
        }

        DateTime nowUtc = DateTime.UtcNow;
        await EmailVerificationCode.InvalidateActiveAsync(connectionFactory, userAccountId, purpose, nowUtc, cancellationToken);

        string rawCode = RandomNumberGenerator.GetInt32(100000, 1000000).ToString();
        string codeHash = HashCode(rawCode);
        DateTime expiresAt = nowUtc.AddMinutes(expiryMinutes > 0 ? expiryMinutes : 10);

        await EmailVerificationCode.InsertAsync(
            connectionFactory,
            userAccountId,
            purpose,
            codeHash,
            expiresAt,
            cancellationToken);

        return rawCode;
    }

    public async Task<bool> VerifyAndConsumeAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string purpose,
        string? rawCode,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(rawCode))
        {
            return false;
        }

        EmailVerificationCode? active = await EmailVerificationCode.GetLatestActiveAsync(
            connectionFactory,
            userAccountId,
            purpose,
            cancellationToken);

        DateTime nowUtc = DateTime.UtcNow;
        if (active is null || active.ExpiresAt <= nowUtc || active.Attempts >= MaxAttempts)
        {
            return false;
        }

        string submittedHash = HashCode(rawCode.Trim());
        byte[] a = Encoding.UTF8.GetBytes(active.CodeHash);
        byte[] b = Encoding.UTF8.GetBytes(submittedHash);

        if (!CryptographicOperations.FixedTimeEquals(a, b))
        {
            await EmailVerificationCode.IncrementAttemptsAsync(
                connectionFactory,
                active.EmailVerificationCodeId,
                cancellationToken);
            return false;
        }

        await EmailVerificationCode.MarkUsedAsync(
            connectionFactory,
            active.EmailVerificationCodeId,
            nowUtc,
            cancellationToken);

        return true;
    }

    private static string HashCode(string rawCode)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawCode));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
