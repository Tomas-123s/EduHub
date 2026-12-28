using System.Data;
using Microsoft.Data.SqlClient;

namespace EduHub.Data.Models;

/// <summary>
/// Represents a one-time invite link in dbo.AccountInvitations.
/// Only the SHA-256 hash of the token is stored.
/// </summary>
public class AccountInvitation
{
    public long AccountInvitationId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public string AccountType { get; set; } = string.Empty;

    public long? TeacherSpaceId { get; set; }

    public long InvitedByPersonId { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public long? UsedByUserAccountId { get; set; }

    public DateTime CreatedAt { get; set; }

    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        string tokenHash,
        string accountType,
        long? teacherSpaceId,
        long invitedByPersonId,
        DateTime expiresAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            INSERT INTO dbo.AccountInvitations (TokenHash, AccountType, TeacherSpaceId, InvitedByPersonId, ExpiresAt)
            OUTPUT INSERTED.AccountInvitationId
            VALUES (@TokenHash, @AccountType, @TeacherSpaceId, @InvitedByPersonId, @ExpiresAt);";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TokenHash", SqlDbType.Char, 64).Value = tokenHash;
        command.Parameters.Add("@AccountType", SqlDbType.NVarChar, 20).Value = accountType;
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = (object?)teacherSpaceId ?? DBNull.Value;
        command.Parameters.Add("@InvitedByPersonId", SqlDbType.BigInt).Value = invitedByPersonId;
        command.Parameters.Add("@ExpiresAt", SqlDbType.DateTime2).Value = expiresAtUtc;

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting invitation did not return an ID.");
        }

        return Convert.ToInt64(result);
    }

    public static async Task<AccountInvitation?> GetByTokenHashAsync(
        DatabaseConnectionFactory connectionFactory,
        string tokenHash,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AccountInvitationId, TokenHash, AccountType, TeacherSpaceId, InvitedByPersonId, ExpiresAt, UsedAt, UsedByUserAccountId, CreatedAt
            FROM dbo.AccountInvitations
            WHERE TokenHash = @TokenHash;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TokenHash", SqlDbType.Char, 64).Value = tokenHash;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return new AccountInvitation
        {
            AccountInvitationId = reader.GetInt64(0),
            TokenHash = reader.GetString(1),
            AccountType = reader.GetString(2),
            TeacherSpaceId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
            InvitedByPersonId = reader.GetInt64(4),
            ExpiresAt = reader.GetDateTime(5),
            UsedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            UsedByUserAccountId = reader.IsDBNull(7) ? null : reader.GetInt64(7),
            CreatedAt = reader.GetDateTime(8),
        };
    }

    public static async Task<bool> MarkUsedAsync(
        DatabaseConnectionFactory connectionFactory,
        long accountInvitationId,
        long usedByUserAccountId,
        DateTime usedAtUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.AccountInvitations
            SET UsedAt = @UsedAt,
                UsedByUserAccountId = @UsedByUserAccountId
            WHERE AccountInvitationId = @AccountInvitationId
              AND UsedAt IS NULL;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@AccountInvitationId", SqlDbType.BigInt).Value = accountInvitationId;
        command.Parameters.Add("@UsedByUserAccountId", SqlDbType.BigInt).Value = usedByUserAccountId;
        command.Parameters.Add("@UsedAt", SqlDbType.DateTime2).Value = usedAtUtc;

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    }
}
