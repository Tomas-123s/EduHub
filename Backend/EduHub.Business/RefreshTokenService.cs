using System.Security.Cryptography;
using System.Text;
using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Issues, rotates, and revokes opaque refresh tokens.
/// Only the SHA-256 hash is persisted in SQL Server.
/// </summary>
public class RefreshTokenService
{
    private const int TokenByteLength = 64;

    /// <summary>
    /// Creates and stores a new refresh token for an account.
    /// Returns the raw token (to send once to the client) and its UTC expiration time.
    /// </summary>
    public async Task<(string Token, DateTime ExpiresAtUtc)> IssueAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        int expiryDays,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        int safeExpiryDays = expiryDays > 0 ? expiryDays : 7;
        string rawToken = GenerateRawToken();
        string tokenHash = HashToken(rawToken);
        DateTime expiresAtUtc = DateTime.UtcNow.AddDays(safeExpiryDays);

        await RefreshToken.InsertAsync(
            connectionFactory,
            userAccountId,
            tokenHash,
            expiresAtUtc,
            cancellationToken);

        return (rawToken, expiresAtUtc);
    }

    /// <summary>
    /// Validates the submitted refresh token, revokes it, and issues a replacement token
    /// atomically inside one database transaction. Returns null when invalid, expired,
    /// revoked, or when the account is not Active.
    /// </summary>
    public async Task<(UserAccount Account, string RefreshToken, DateTime ExpiresAtUtc)?> RotateAsync(
        DatabaseConnectionFactory connectionFactory,
        string rawRefreshToken,
        int expiryDays,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return null;
        }

        string currentHash = HashToken(rawRefreshToken.Trim());
        DateTime nowUtc = DateTime.UtcNow;
        int safeExpiryDays = expiryDays > 0 ? expiryDays : 7;

        await using DatabaseTransaction transaction =
            await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

        RefreshToken? existing = await RefreshToken.GetByTokenHashAsync(
            transaction,
            currentHash,
            cancellationToken);

        if (existing is null || existing.RevokedAt is not null || existing.ExpiresAt <= nowUtc)
        {
            return null;
        }

        UserAccount? account = await UserAccount.GetByIdAsync(
            transaction,
            existing.UserAccountId,
            cancellationToken);

        if (account is null || !string.Equals(account.AccountStatus, "Active", StringComparison.Ordinal))
        {
            return null;
        }

        string newRawToken = GenerateRawToken();
        string newHash = HashToken(newRawToken);
        DateTime newExpiresAtUtc = nowUtc.AddDays(safeExpiryDays);

        bool revoked = await RefreshToken.RevokeAsync(
            transaction,
            existing.RefreshTokenId,
            newHash,
            nowUtc,
            cancellationToken);

        if (!revoked)
        {
            // Another concurrent request already rotated or revoked this token.
            return null;
        }

        await RefreshToken.InsertAsync(
            transaction,
            account.UserAccountId,
            newHash,
            newExpiresAtUtc,
            cancellationToken);

        await transaction.CommitAsync(cancellationToken);

        return (account, newRawToken, newExpiresAtUtc);
    }

    /// <summary>
    /// Revokes a refresh token on logout. Returns true when an active token was revoked.
    /// </summary>
    public async Task<bool> RevokeAsync(
        DatabaseConnectionFactory connectionFactory,
        string rawRefreshToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(rawRefreshToken))
        {
            return false;
        }

        string tokenHash = HashToken(rawRefreshToken.Trim());
        RefreshToken? existing = await RefreshToken.GetByTokenHashAsync(
            connectionFactory,
            tokenHash,
            cancellationToken);

        if (existing is null || existing.RevokedAt is not null)
        {
            return false;
        }

        return await RefreshToken.RevokeAsync(
            connectionFactory,
            existing.RefreshTokenId,
            null,
            DateTime.UtcNow,
            cancellationToken);
    }

    private static string GenerateRawToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(TokenByteLength);
        return Convert.ToBase64String(bytes);
    }

    private static string HashToken(string rawToken)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
