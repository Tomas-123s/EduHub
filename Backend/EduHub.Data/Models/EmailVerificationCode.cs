using System.Data;
using Microsoft.Data.SqlClient;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.EmailVerificationCodes.
/// Only the SHA-256 hash of the 6-digit OTP code is stored.
/// </summary>
public class EmailVerificationCode
{
    public long EmailVerificationCodeId { get; set; }

    public long UserAccountId { get; set; }

    public string Purpose { get; set; } = string.Empty;

    public string CodeHash { get; set; } = string.Empty;

    public DateTime ExpiresAt { get; set; }

    public int Attempts { get; set; }

    public DateTime? UsedAt { get; set; }

    public DateTime CreatedAt { get; set; }

    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string purpose,
        string codeHash,
        DateTime expiresAt,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO dbo.EmailVerificationCodes (UserAccountId, Purpose, CodeHash, ExpiresAt)
            OUTPUT INSERTED.EmailVerificationCodeId
            VALUES (@UserAccountId, @Purpose, @CodeHash, @ExpiresAt);";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;
        command.Parameters.Add("@Purpose", SqlDbType.NVarChar, 30).Value = purpose;
        command.Parameters.Add("@CodeHash", SqlDbType.Char, 64).Value = codeHash;
        command.Parameters.Add("@ExpiresAt", SqlDbType.DateTime2).Value = expiresAt;

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting verification code did not return an ID.");
        }

        return Convert.ToInt64(result);
    }

    public static async Task InvalidateActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string purpose,
        DateTime usedAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.EmailVerificationCodes
            SET UsedAt = @UsedAt
            WHERE UserAccountId = @UserAccountId
              AND Purpose = @Purpose
              AND UsedAt IS NULL;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;
        command.Parameters.Add("@Purpose", SqlDbType.NVarChar, 30).Value = purpose;
        command.Parameters.Add("@UsedAt", SqlDbType.DateTime2).Value = usedAtUtc;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static async Task<EmailVerificationCode?> GetLatestActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string purpose,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TOP 1 EmailVerificationCodeId, UserAccountId, Purpose, CodeHash, ExpiresAt, Attempts, UsedAt, CreatedAt
            FROM dbo.EmailVerificationCodes
            WHERE UserAccountId = @UserAccountId
              AND Purpose = @Purpose
              AND UsedAt IS NULL
            ORDER BY CreatedAt DESC, EmailVerificationCodeId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;
        command.Parameters.Add("@Purpose", SqlDbType.NVarChar, 30).Value = purpose;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new EmailVerificationCode
        {
            EmailVerificationCodeId = reader.GetInt64(0),
            UserAccountId = reader.GetInt64(1),
            Purpose = reader.GetString(2),
            CodeHash = reader.GetString(3),
            ExpiresAt = reader.GetDateTime(4),
            Attempts = reader.GetInt32(5),
            UsedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            CreatedAt = reader.GetDateTime(7),
        };
    }

    public static async Task IncrementAttemptsAsync(
        DatabaseConnectionFactory connectionFactory,
        long emailVerificationCodeId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.EmailVerificationCodes
            SET Attempts = Attempts + 1
            WHERE EmailVerificationCodeId = @Id;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.BigInt).Value = emailVerificationCodeId;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static async Task MarkUsedAsync(
        DatabaseConnectionFactory connectionFactory,
        long emailVerificationCodeId,
        DateTime usedAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.EmailVerificationCodes
            SET UsedAt = @UsedAt
            WHERE EmailVerificationCodeId = @Id;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@Id", SqlDbType.BigInt).Value = emailVerificationCodeId;
        command.Parameters.Add("@UsedAt", SqlDbType.DateTime2).Value = usedAtUtc;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
