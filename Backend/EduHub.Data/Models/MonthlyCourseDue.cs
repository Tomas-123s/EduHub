using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.MonthlyCourseDues and provides ADO.NET operations for the table.
/// </summary>
public class MonthlyCourseDue
{
    public long MonthlyCourseDueId { get; set; }

    public long MonthlyCommissionStatementId { get; set; }

    public long? CourseId { get; set; }

    public long CourseIdSnapshot { get; set; }

    public string CourseTitleSnapshot { get; set; } = string.Empty;

    public int CountedStudentCount { get; set; } = 0;

    public decimal AmountDue { get; set; } = 0m;

    public DateTime CalculatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.MonthlyCourseDues ordered by primary key.
    /// </summary>
    public static async Task<List<MonthlyCourseDue>> GetAllAsync(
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
    public static async Task<List<MonthlyCourseDue>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<MonthlyCourseDue>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCourseDueId, MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue, CalculatedAt
            FROM dbo.MonthlyCourseDues
            ORDER BY MonthlyCourseDueId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<MonthlyCourseDue> items = new List<MonthlyCourseDue>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCourseDue(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<MonthlyCourseDue?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCourseDueId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, monthlyCourseDueId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<MonthlyCourseDue?> GetByIdAsync(
        DatabaseTransaction transaction,
        long monthlyCourseDueId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, monthlyCourseDueId, cancellationToken);
    }

    private static async Task<MonthlyCourseDue?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCourseDueId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCourseDueId, MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue, CalculatedAt
            FROM dbo.MonthlyCourseDues
            WHERE MonthlyCourseDueId = @MonthlyCourseDueId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, monthlyCourseDueId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCourseDue(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.MonthlyCourseDues and returns the generated MonthlyCourseDueId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        MonthlyCourseDue entity, CancellationToken cancellationToken = default)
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
        MonthlyCourseDue entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCourseDue entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.MonthlyCourseDues (MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue)
            OUTPUT INSERTED.MonthlyCourseDueId
            VALUES (@MonthlyCommissionStatementId, @CourseId, @CourseIdSnapshot, @CourseTitleSnapshot, @CountedStudentCount, @AmountDue);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@CountedStudentCount", SqlDbType.Int, entity.CountedStudentCount);
        AddParameter(command, "@AmountDue", SqlDbType.Decimal, entity.AmountDue, precision: 12, scale: 2);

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
        MonthlyCourseDue entity, CancellationToken cancellationToken = default)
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
        MonthlyCourseDue entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCourseDue entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.MonthlyCourseDues
            SET MonthlyCommissionStatementId = @MonthlyCommissionStatementId,
            CourseId = @CourseId,
            CourseIdSnapshot = @CourseIdSnapshot,
            CourseTitleSnapshot = @CourseTitleSnapshot,
            CountedStudentCount = @CountedStudentCount,
            AmountDue = @AmountDue,
            CalculatedAt = @CalculatedAt
            WHERE MonthlyCourseDueId = @MonthlyCourseDueId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@CountedStudentCount", SqlDbType.Int, entity.CountedStudentCount);
        AddParameter(command, "@AmountDue", SqlDbType.Decimal, entity.AmountDue, precision: 12, scale: 2);
        AddParameter(command, "@CalculatedAt", SqlDbType.DateTime2, entity.CalculatedAt);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, entity.MonthlyCourseDueId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCourseDueId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, monthlyCourseDueId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long monthlyCourseDueId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, monthlyCourseDueId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCourseDueId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.MonthlyCourseDues
            WHERE MonthlyCourseDueId = @MonthlyCourseDueId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, monthlyCourseDueId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByStatementId query.
    /// </summary>
    public static async Task<List<MonthlyCourseDue>> GetByStatementIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionStatementId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCourseDueId, MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue, CalculatedAt
            FROM dbo.MonthlyCourseDues
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId
            ORDER BY MonthlyCourseDueId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<MonthlyCourseDue> items = new List<MonthlyCourseDue>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCourseDue(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByStatementId query.
    /// </summary>
    public static async Task<List<MonthlyCourseDue>> GetByStatementIdAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionStatementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT MonthlyCourseDueId, MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue, CalculatedAt
            FROM dbo.MonthlyCourseDues
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId
            ORDER BY MonthlyCourseDueId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<MonthlyCourseDue> items = new List<MonthlyCourseDue>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCourseDue(reader));
        }

        return items;
    }

    private static MonthlyCourseDue MapMonthlyCourseDue(SqlDataReader reader)
    {
        return new MonthlyCourseDue
        {
            MonthlyCourseDueId = reader.GetInt64(0),
            MonthlyCommissionStatementId = reader.GetInt64(1),
            CourseId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
            CourseIdSnapshot = reader.GetInt64(3),
            CourseTitleSnapshot = reader.GetString(4),
            CountedStudentCount = reader.GetInt32(5),
            AmountDue = reader.GetDecimal(6),
            CalculatedAt = reader.GetDateTime(7),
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
