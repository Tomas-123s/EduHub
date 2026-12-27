using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.MonthlyCommissionStatements and provides ADO.NET operations for the table.
/// </summary>
public class MonthlyCommissionStatement
{
    public long MonthlyCommissionStatementId { get; set; }

    public long? TeacherSpaceId { get; set; }

    public long TeacherSpaceIdSnapshot { get; set; }

    public string TeacherSpaceNameSnapshot { get; set; } = string.Empty;

    public long TeacherPersonIdSnapshot { get; set; }

    public string TeacherNameSnapshot { get; set; } = string.Empty;

    public string TeacherPhoneSnapshot { get; set; } = string.Empty;

    public short BillingYear { get; set; }

    public byte BillingMonth { get; set; }

    public DateTime PeriodStart { get; set; }

    public DateTime PeriodEnd { get; set; }

    public DateTime DueAt { get; set; }

    public DateTime CurrentDueAt { get; set; }

    public string Status { get; set; } = "Generated";

    public decimal TotalAmountDue { get; set; } = 0m;

    public DateTime GeneratedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.MonthlyCommissionStatements ordered by primary key.
    /// </summary>
    public static List<MonthlyCommissionStatement> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT MonthlyCommissionStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue, GeneratedAt
            FROM dbo.MonthlyCommissionStatements
            ORDER BY MonthlyCommissionStatementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<MonthlyCommissionStatement> items = new List<MonthlyCommissionStatement>();
        while (reader.Read())
        {
            items.Add(MapMonthlyCommissionStatement(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static MonthlyCommissionStatement? GetById(DatabaseConnectionFactory connectionFactory, long monthlyCommissionStatementId)
    {
        const string sql = @"
            SELECT MonthlyCommissionStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue, GeneratedAt
            FROM dbo.MonthlyCommissionStatements
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapMonthlyCommissionStatement(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.MonthlyCommissionStatements and returns the generated MonthlyCommissionStatementId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, MonthlyCommissionStatement entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.MonthlyCommissionStatements (TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue)
            OUTPUT INSERTED.MonthlyCommissionStatementId
            VALUES (@TeacherSpaceId, @TeacherSpaceIdSnapshot, @TeacherSpaceNameSnapshot, @TeacherPersonIdSnapshot, @TeacherNameSnapshot, @TeacherPhoneSnapshot, @BillingYear, @BillingMonth, @PeriodStart, @PeriodEnd, @DueAt, @CurrentDueAt, @Status, @TotalAmountDue);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherSpaceNameSnapshot", SqlDbType.NVarChar, entity.TeacherSpaceNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@BillingYear", SqlDbType.SmallInt, entity.BillingYear);
        AddParameter(command, "@BillingMonth", SqlDbType.TinyInt, entity.BillingMonth);
        AddParameter(command, "@PeriodStart", SqlDbType.Date, entity.PeriodStart);
        AddParameter(command, "@PeriodEnd", SqlDbType.Date, entity.PeriodEnd);
        AddParameter(command, "@DueAt", SqlDbType.DateTime2, entity.DueAt);
        AddParameter(command, "@CurrentDueAt", SqlDbType.DateTime2, entity.CurrentDueAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TotalAmountDue", SqlDbType.Decimal, entity.TotalAmountDue, precision: 12, scale: 2);

        object? result = command.ExecuteScalar();
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, MonthlyCommissionStatement entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.MonthlyCommissionStatements
            SET TeacherSpaceId = @TeacherSpaceId,
            TeacherSpaceIdSnapshot = @TeacherSpaceIdSnapshot,
            TeacherSpaceNameSnapshot = @TeacherSpaceNameSnapshot,
            TeacherPersonIdSnapshot = @TeacherPersonIdSnapshot,
            TeacherNameSnapshot = @TeacherNameSnapshot,
            TeacherPhoneSnapshot = @TeacherPhoneSnapshot,
            BillingYear = @BillingYear,
            BillingMonth = @BillingMonth,
            PeriodStart = @PeriodStart,
            PeriodEnd = @PeriodEnd,
            DueAt = @DueAt,
            CurrentDueAt = @CurrentDueAt,
            Status = @Status,
            TotalAmountDue = @TotalAmountDue,
            GeneratedAt = @GeneratedAt
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherSpaceNameSnapshot", SqlDbType.NVarChar, entity.TeacherSpaceNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@BillingYear", SqlDbType.SmallInt, entity.BillingYear);
        AddParameter(command, "@BillingMonth", SqlDbType.TinyInt, entity.BillingMonth);
        AddParameter(command, "@PeriodStart", SqlDbType.Date, entity.PeriodStart);
        AddParameter(command, "@PeriodEnd", SqlDbType.Date, entity.PeriodEnd);
        AddParameter(command, "@DueAt", SqlDbType.DateTime2, entity.DueAt);
        AddParameter(command, "@CurrentDueAt", SqlDbType.DateTime2, entity.CurrentDueAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TotalAmountDue", SqlDbType.Decimal, entity.TotalAmountDue, precision: 12, scale: 2);
        AddParameter(command, "@GeneratedAt", SqlDbType.DateTime2, entity.GeneratedAt);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long monthlyCommissionStatementId)
    {
        const string sql = @"
            DELETE FROM dbo.MonthlyCommissionStatements
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        return command.ExecuteNonQuery() > 0;
    }

    private static MonthlyCommissionStatement MapMonthlyCommissionStatement(SqlDataReader reader)
    {
        return new MonthlyCommissionStatement
        {
            MonthlyCommissionStatementId = reader.GetInt64(0),
            TeacherSpaceId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            TeacherSpaceIdSnapshot = reader.GetInt64(2),
            TeacherSpaceNameSnapshot = reader.GetString(3),
            TeacherPersonIdSnapshot = reader.GetInt64(4),
            TeacherNameSnapshot = reader.GetString(5),
            TeacherPhoneSnapshot = reader.GetString(6),
            BillingYear = reader.GetInt16(7),
            BillingMonth = reader.GetByte(8),
            PeriodStart = reader.GetDateTime(9),
            PeriodEnd = reader.GetDateTime(10),
            DueAt = reader.GetDateTime(11),
            CurrentDueAt = reader.GetDateTime(12),
            Status = reader.GetString(13),
            TotalAmountDue = reader.GetDecimal(14),
            GeneratedAt = reader.GetDateTime(15),
        };
    }

    private static void AddParameter(
        SqlCommand command,
        string name,
        SqlDbType type,
        object? value,
        int size = 0,
        byte precision = 0,
        byte scale = 0)
    {
        SqlParameter parameter = command.Parameters.Add(name, type);
        if (size != 0)
        {
            parameter.Size = size;
        }

        if (precision > 0)
        {
            parameter.Precision = precision;
            parameter.Scale = scale;
        }

        parameter.Value = value ?? DBNull.Value;
    }
}
