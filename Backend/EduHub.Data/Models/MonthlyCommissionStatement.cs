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
    public static async Task<List<MonthlyCommissionStatement>> GetAllAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetAllCoreAsync(connection, null, cancellationToken);
    }

    /// <summary>
    /// Runs GetAll inside an existing database transaction.
    /// </summary>
    public static async Task<List<MonthlyCommissionStatement>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<MonthlyCommissionStatement>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue, GeneratedAt
            FROM dbo.MonthlyCommissionStatements
            ORDER BY MonthlyCommissionStatementId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<MonthlyCommissionStatement> items = new List<MonthlyCommissionStatement>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCommissionStatement(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<MonthlyCommissionStatement?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionStatementId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, monthlyCommissionStatementId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<MonthlyCommissionStatement?> GetByIdAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionStatementId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, monthlyCommissionStatementId, cancellationToken);
    }

    private static async Task<MonthlyCommissionStatement?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCommissionStatementId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue, GeneratedAt
            FROM dbo.MonthlyCommissionStatements
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionStatement(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.MonthlyCommissionStatements and returns the generated MonthlyCommissionStatementId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        MonthlyCommissionStatement entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        MonthlyCommissionStatement entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCommissionStatement entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.MonthlyCommissionStatements (TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue)
            OUTPUT INSERTED.MonthlyCommissionStatementId
            VALUES (@TeacherSpaceId, @TeacherSpaceIdSnapshot, @TeacherSpaceNameSnapshot, @TeacherPersonIdSnapshot, @TeacherNameSnapshot, @TeacherPhoneSnapshot, @BillingYear, @BillingMonth, @PeriodStart, @PeriodEnd, @DueAt, @CurrentDueAt, @Status, @TotalAmountDue);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        MonthlyCommissionStatement entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Update inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseTransaction transaction,
        MonthlyCommissionStatement entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCommissionStatement entity, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionStatementId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, monthlyCommissionStatementId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionStatementId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, monthlyCommissionStatementId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCommissionStatementId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.MonthlyCommissionStatements
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndPeriod query.
    /// </summary>
    public static async Task<MonthlyCommissionStatement?> GetByTeacherSpaceAndPeriodAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        short billingYear,
        byte billingMonth,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue, GeneratedAt
            FROM dbo.MonthlyCommissionStatements
            WHERE TeacherSpaceIdSnapshot = @TeacherSpaceId AND BillingYear = @BillingYear AND BillingMonth = @BillingMonth
            ORDER BY MonthlyCommissionStatementId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@BillingYear", SqlDbType.SmallInt, billingYear);
        AddParameter(command, "@BillingMonth", SqlDbType.TinyInt, billingMonth);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionStatement(reader);
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndPeriod query.
    /// </summary>
    public static async Task<MonthlyCommissionStatement?> GetByTeacherSpaceAndPeriodAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        short billingYear,
        byte billingMonth,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT MonthlyCommissionStatementId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, BillingYear, BillingMonth, PeriodStart, PeriodEnd, DueAt, CurrentDueAt, Status, TotalAmountDue, GeneratedAt
            FROM dbo.MonthlyCommissionStatements
            WHERE TeacherSpaceIdSnapshot = @TeacherSpaceId AND BillingYear = @BillingYear AND BillingMonth = @BillingMonth
            ORDER BY MonthlyCommissionStatementId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@BillingYear", SqlDbType.SmallInt, billingYear);
        AddParameter(command, "@BillingMonth", SqlDbType.TinyInt, billingMonth);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionStatement(reader);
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
