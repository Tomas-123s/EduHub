using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>Stores the Paymob connected merchant account used for TeacherSpace split settlement.</summary>
public class TeacherPaymentAccount
{
    public long TeacherSpaceId { get; set; }
    public string PaymentProvider { get; set; } = "Paymob";
    public string MerchantAccountId { get; set; } = string.Empty;
    public bool IsActive { get; set; }
    public long UpdatedByPersonId { get; set; }
    public DateTime UpdatedAt { get; set; }

    public static async Task<TeacherPaymentAccount?> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        const string sql = @"
            SELECT TeacherSpaceId, PaymentProvider, MerchantAccountId, IsActive, UpdatedByPersonId, UpdatedAt
            FROM dbo.TeacherPaymentAccounts WHERE TeacherSpaceId = @TeacherSpaceId;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = teacherSpaceId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new TeacherPaymentAccount
        {
            TeacherSpaceId = reader.GetInt64(0),
            PaymentProvider = reader.GetString(1),
            MerchantAccountId = reader.GetString(2),
            IsActive = reader.GetBoolean(3),
            UpdatedByPersonId = reader.GetInt64(4),
            UpdatedAt = reader.GetDateTime(5)
        };
    }

    public static async Task SaveAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherPaymentAccount account,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(account);
        const string sql = @"
            UPDATE dbo.TeacherPaymentAccounts
            SET MerchantAccountId = @MerchantAccountId, IsActive = @IsActive,
                UpdatedByPersonId = @UpdatedByPersonId, UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherSpaceId = @TeacherSpaceId;
            IF @@ROWCOUNT = 0
                INSERT INTO dbo.TeacherPaymentAccounts
                    (TeacherSpaceId, PaymentProvider, MerchantAccountId, IsActive, UpdatedByPersonId)
                VALUES (@TeacherSpaceId, N'Paymob', @MerchantAccountId, @IsActive, @UpdatedByPersonId);";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@TeacherSpaceId", SqlDbType.BigInt).Value = account.TeacherSpaceId;
        AddText(command, "@MerchantAccountId", account.MerchantAccountId, 100);
        command.Parameters.Add("@IsActive", SqlDbType.Bit).Value = account.IsActive;
        command.Parameters.Add("@UpdatedByPersonId", SqlDbType.BigInt).Value = account.UpdatedByPersonId;
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static void AddText(SqlCommand command, string name, string value, int size)
    {
        SqlParameter parameter = command.Parameters.Add(name, SqlDbType.NVarChar, size);
        parameter.Value = value;
    }
}
