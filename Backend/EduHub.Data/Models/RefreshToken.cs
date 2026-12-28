using System.Data;
using Microsoft.Data.SqlClient;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.RefreshTokens.
/// Only the SHA-256 hash of the token is stored, never the raw token.
/// </summary>
public class RefreshToken
{
    public long RefreshTokenId { get; set; }

    public long UserAccountId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? RevokedAt { get; set; }

    public string? ReplacedByTokenHash { get; set; }

    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string tokenHash,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, userAccountId, tokenHash, expiresAt, cancellationToken);
    }

    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        long userAccountId,
        string tokenHash,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(
            transaction.Connection,
            transaction.Transaction,
            userAccountId,
            tokenHash,
            expiresAt,
            cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long userAccountId,
        string tokenHash,
        DateTime expiresAt,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO dbo.RefreshTokens (UserAccountId, TokenHash, ExpiresAt)
            OUTPUT INSERTED.RefreshTokenId
            VALUES (@UserAccountId, @TokenHash, @ExpiresAt);";

        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;
        command.Parameters.Add("@TokenHash", SqlDbType.Char, 64).Value = tokenHash;
        command.Parameters.Add("@ExpiresAt", SqlDbType.DateTime2).Value = expiresAt;

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the refresh token did not return a RefreshTokenId.");
        }

        return Convert.ToInt64(result);
    }

    public static async Task<RefreshToken?> GetByTokenHashAsync(
        DatabaseConnectionFactory connectionFactory,
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByTokenHashCoreAsync(connection, null, tokenHash, cancellationToken);
    }

    public static async Task<RefreshToken?> GetByTokenHashAsync(
        DatabaseTransaction transaction,
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByTokenHashCoreAsync(
            transaction.Connection,
            transaction.Transaction,
            tokenHash,
            cancellationToken);
    }

    private static async Task<RefreshToken?> GetByTokenHashCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        string tokenHash,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT RefreshTokenId, UserAccountId, TokenHash, ExpiresAt, CreatedAt, RevokedAt, ReplacedByTokenHash
            FROM dbo.RefreshTokens
            WHERE TokenHash = @TokenHash;";

        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@TokenHash", SqlDbType.Char, 64).Value = tokenHash;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new RefreshToken
        {
            RefreshTokenId = reader.GetInt64(0),
            UserAccountId = reader.GetInt64(1),
            TokenHash = reader.GetString(2),
            ExpiresAt = reader.GetDateTime(3),
            CreatedAt = reader.GetDateTime(4),
            RevokedAt = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            ReplacedByTokenHash = reader.IsDBNull(6) ? null : reader.GetString(6)
        };
    }

    public static async Task<bool> RevokeAsync(
        DatabaseConnectionFactory connectionFactory,
        long refreshTokenId,
        string? replacedByTokenHash,
        DateTime revokedAtUtc,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await RevokeCoreAsync(
            connection,
            null,
            refreshTokenId,
            replacedByTokenHash,
            revokedAtUtc,
            cancellationToken);
    }

    public static async Task<bool> RevokeAsync(
        DatabaseTransaction transaction,
        long refreshTokenId,
        string? replacedByTokenHash,
        DateTime revokedAtUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await RevokeCoreAsync(
            transaction.Connection,
            transaction.Transaction,
            refreshTokenId,
            replacedByTokenHash,
            revokedAtUtc,
            cancellationToken);
    }

    private static async Task<bool> RevokeCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long refreshTokenId,
        string? replacedByTokenHash,
        DateTime revokedAtUtc,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            UPDATE dbo.RefreshTokens
            SET RevokedAt = @RevokedAt,
                ReplacedByTokenHash = @ReplacedByTokenHash
            WHERE RefreshTokenId = @RefreshTokenId
              AND RevokedAt IS NULL;";

        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@RefreshTokenId", SqlDbType.BigInt).Value = refreshTokenId;
        command.Parameters.Add("@RevokedAt", SqlDbType.DateTime2).Value = revokedAtUtc;
        command.Parameters.Add("@ReplacedByTokenHash", SqlDbType.Char, 64).Value =
            (object?)replacedByTokenHash ?? DBNull.Value;

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    }
}
