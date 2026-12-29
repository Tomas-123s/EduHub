using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>Monthly snapshot of successful video upload fees owed by one teacher.</summary>
public class TeacherUsageStatement
{
    public long TeacherUsageStatementId { get; set; }
    public long? TeacherSpaceId { get; set; }
    public long TeacherSpaceIdSnapshot { get; set; }
    public string TeacherSpaceNameSnapshot { get; set; } = string.Empty;
    public long TeacherPersonIdSnapshot { get; set; }
    public string TeacherNameSnapshot { get; set; } = string.Empty;
    public short BillingYear { get; set; }
    public byte BillingMonth { get; set; }
    public decimal TotalVideoFeeAmount { get; set; }
    public string Status { get; set; } = "Generated";
    public DateTime GeneratedAt { get; set; }

    public static async Task<TeacherUsageStatement?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long statementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        const string sql = @"
            SELECT TeacherUsageStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot,
                   TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot,
                   BillingYear, BillingMonth, TotalVideoFeeAmount, Status, GeneratedAt
            FROM dbo.TeacherUsageStatements WHERE TeacherUsageStatementId = @StatementId;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StatementId", SqlDbType.BigInt, statementId);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    /// <summary>Returns statements for one space, newest period first.</summary>
    public static async Task<List<TeacherUsageStatement>> GetByTeacherSpaceAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        const string sql = @"
            SELECT TeacherUsageStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot,
                   TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot,
                   BillingYear, BillingMonth, TotalVideoFeeAmount, Status, GeneratedAt
            FROM dbo.TeacherUsageStatements
            WHERE TeacherSpaceIdSnapshot = @TeacherSpaceId
            ORDER BY BillingYear DESC, BillingMonth DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherUsageStatement> items = new List<TeacherUsageStatement>();
        while (await reader.ReadAsync(cancellationToken)) items.Add(Map(reader));
        return items;
    }

    /// <summary>
    /// Bills all Unbilled fees for a space and month in one transaction. Unique period
    /// constraints make retries safe; an already generated statement is returned as-is.
    /// </summary>
    public static async Task<long> GenerateAsync(
        DatabaseTransaction transaction,
        TeacherSpace space,
        Person teacher,
        short year,
        byte month,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(space);
        ArgumentNullException.ThrowIfNull(teacher);
        if (month is < 1 or > 12) throw new ArgumentOutOfRangeException(nameof(month));

        const string existingSql = @"
            SELECT TeacherUsageStatementId FROM dbo.TeacherUsageStatements
            WHERE TeacherSpaceIdSnapshot = @SpaceId AND BillingYear = @Year AND BillingMonth = @Month;";
        await using (SqlCommand existing = new SqlCommand(existingSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(existing, "@SpaceId", SqlDbType.BigInt, space.TeacherSpaceId);
            AddParameter(existing, "@Year", SqlDbType.SmallInt, year);
            AddParameter(existing, "@Month", SqlDbType.TinyInt, month);
            object? id = await existing.ExecuteScalarAsync(cancellationToken);
            if (id is not null && id != DBNull.Value) return Convert.ToInt64(id);
        }

        const string insertSql = @"
            INSERT INTO dbo.TeacherUsageStatements
                (TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot,
                 TeacherPersonIdSnapshot, TeacherNameSnapshot, BillingYear, BillingMonth,
                 TotalVideoFeeAmount, Status)
            OUTPUT INSERTED.TeacherUsageStatementId
            SELECT @SpaceId, @SpaceId, @SpaceName, @TeacherId, @TeacherName, @Year, @Month,
                   COALESCE(SUM(f.FeeAmountSnapshot), 0), N'Generated'
            FROM dbo.VideoUsageFees f WITH (UPDLOCK, HOLDLOCK)
            WHERE f.TeacherSpaceIdSnapshot = @SpaceId AND f.Status = N'Unbilled'
              AND f.CreatedAt >= DATEFROMPARTS(@Year, @Month, 1)
              AND f.CreatedAt < DATEADD(MONTH, 1, DATEFROMPARTS(@Year, @Month, 1));";
        await using SqlCommand insert = new SqlCommand(insertSql, transaction.Connection, transaction.Transaction);
        AddParameter(insert, "@SpaceId", SqlDbType.BigInt, space.TeacherSpaceId);
        AddParameter(insert, "@SpaceName", SqlDbType.NVarChar, space.Name, 150);
        AddParameter(insert, "@TeacherId", SqlDbType.BigInt, teacher.PersonId);
        AddParameter(insert, "@TeacherName", SqlDbType.NVarChar, teacher.FullName, 200);
        AddParameter(insert, "@Year", SqlDbType.SmallInt, year);
        AddParameter(insert, "@Month", SqlDbType.TinyInt, month);
        long statementId = Convert.ToInt64(await insert.ExecuteScalarAsync(cancellationToken));

        const string updateSql = @"
            UPDATE dbo.VideoUsageFees
            SET TeacherUsageStatementId = @StatementId, Status = N'Billed'
            WHERE TeacherSpaceIdSnapshot = @SpaceId AND Status = N'Unbilled'
              AND CreatedAt >= DATEFROMPARTS(@Year, @Month, 1)
              AND CreatedAt < DATEADD(MONTH, 1, DATEFROMPARTS(@Year, @Month, 1));";
        await using SqlCommand update = new SqlCommand(updateSql, transaction.Connection, transaction.Transaction);
        AddParameter(update, "@StatementId", SqlDbType.BigInt, statementId);
        AddParameter(update, "@SpaceId", SqlDbType.BigInt, space.TeacherSpaceId);
        AddParameter(update, "@Year", SqlDbType.SmallInt, year);
        AddParameter(update, "@Month", SqlDbType.TinyInt, month);
        await update.ExecuteNonQueryAsync(cancellationToken);
        return statementId;
    }

    private static TeacherUsageStatement Map(SqlDataReader reader) => new TeacherUsageStatement
    {
        TeacherUsageStatementId = reader.GetInt64(0),
        TeacherSpaceId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
        TeacherSpaceIdSnapshot = reader.GetInt64(2),
        TeacherSpaceNameSnapshot = reader.GetString(3),
        TeacherPersonIdSnapshot = reader.GetInt64(4),
        TeacherNameSnapshot = reader.GetString(5),
        BillingYear = reader.GetInt16(6),
        BillingMonth = reader.GetByte(7),
        TotalVideoFeeAmount = reader.GetDecimal(8),
        Status = reader.GetString(9),
        GeneratedAt = reader.GetDateTime(10)
    };

    private static void AddParameter(SqlCommand command, string name, SqlDbType type, object value, int size = 0)
    {
        SqlParameter parameter = command.Parameters.Add(name, type);
        if (size > 0) parameter.Size = size;
        parameter.Value = value;
    }
}
