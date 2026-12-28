using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentAttempts and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentAttempt
{
    public long AssessmentAttemptId { get; set; }

    public long AssessmentId { get; set; }

    public long CourseEnrollmentId { get; set; }

    public byte AttemptNumber { get; set; } = 1;

    public DateTime StartedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public string Status { get; set; } = "InProgress";

    public decimal? TotalMarks { get; set; }

    public decimal? EarnedMarks { get; set; }

    public string GradingStatus { get; set; } = "NotStarted";

    /// <summary>
    /// Returns all rows from dbo.AssessmentAttempts ordered by primary key.
    /// </summary>
    public static async Task<List<AssessmentAttempt>> GetAllAsync(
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
    public static async Task<List<AssessmentAttempt>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<AssessmentAttempt>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            ORDER BY AssessmentAttemptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<AssessmentAttempt> items = new List<AssessmentAttempt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentAttempt(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<AssessmentAttempt?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, assessmentAttemptId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<AssessmentAttempt?> GetByIdAsync(
        DatabaseTransaction transaction,
        long assessmentAttemptId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, assessmentAttemptId, cancellationToken);
    }

    private static async Task<AssessmentAttempt?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentAttemptId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            WHERE AssessmentAttemptId = @AssessmentAttemptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, assessmentAttemptId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAssessmentAttempt(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentAttempts and returns the generated AssessmentAttemptId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        AssessmentAttempt entity, CancellationToken cancellationToken = default)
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
        AssessmentAttempt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentAttempt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentAttempts (AssessmentId, CourseEnrollmentId, AttemptNumber, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus)
            OUTPUT INSERTED.AssessmentAttemptId
            VALUES (@AssessmentId, @CourseEnrollmentId, @AttemptNumber, @SubmittedAt, @Status, @TotalMarks, @EarnedMarks, @GradingStatus);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);
        AddParameter(command, "@AttemptNumber", SqlDbType.TinyInt, entity.AttemptNumber);
        AddParameter(command, "@SubmittedAt", SqlDbType.DateTime2, entity.SubmittedAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TotalMarks", SqlDbType.Decimal, entity.TotalMarks, precision: 8, scale: 2);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);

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
        AssessmentAttempt entity, CancellationToken cancellationToken = default)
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
        AssessmentAttempt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentAttempt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentAttempts
            SET AssessmentId = @AssessmentId,
            CourseEnrollmentId = @CourseEnrollmentId,
            AttemptNumber = @AttemptNumber,
            StartedAt = @StartedAt,
            SubmittedAt = @SubmittedAt,
            Status = @Status,
            TotalMarks = @TotalMarks,
            EarnedMarks = @EarnedMarks,
            GradingStatus = @GradingStatus
            WHERE AssessmentAttemptId = @AssessmentAttemptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);
        AddParameter(command, "@AttemptNumber", SqlDbType.TinyInt, entity.AttemptNumber);
        AddParameter(command, "@StartedAt", SqlDbType.DateTime2, entity.StartedAt);
        AddParameter(command, "@SubmittedAt", SqlDbType.DateTime2, entity.SubmittedAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TotalMarks", SqlDbType.Decimal, entity.TotalMarks, precision: 8, scale: 2);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, entity.AssessmentAttemptId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, assessmentAttemptId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long assessmentAttemptId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, assessmentAttemptId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentAttemptId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentAttempts
            WHERE AssessmentAttemptId = @AssessmentAttemptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, assessmentAttemptId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByAssessmentAndEnrollment query.
    /// </summary>
    public static async Task<List<AssessmentAttempt>> GetByAssessmentAndEnrollmentAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            WHERE AssessmentId = @AssessmentId AND CourseEnrollmentId = @CourseEnrollmentId
            ORDER BY AssessmentAttemptId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentAttempt> items = new List<AssessmentAttempt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentAttempt(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByAssessmentAndEnrollment query inside an existing database transaction.
    /// </summary>
    public static async Task<List<AssessmentAttempt>> GetByAssessmentAndEnrollmentAsync(
        DatabaseTransaction transaction,
        long assessmentId,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            WHERE AssessmentId = @AssessmentId AND CourseEnrollmentId = @CourseEnrollmentId
            ORDER BY AssessmentAttemptId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentAttempt> items = new List<AssessmentAttempt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentAttempt(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByAssessmentId query.
    /// </summary>
    public static async Task<List<AssessmentAttempt>> GetByAssessmentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            WHERE AssessmentId = @AssessmentId
            ORDER BY AssessmentAttemptId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentAttempt> items = new List<AssessmentAttempt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentAttempt(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByEnrollmentId query.
    /// </summary>
    public static async Task<List<AssessmentAttempt>> GetByEnrollmentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            WHERE CourseEnrollmentId = @CourseEnrollmentId
            ORDER BY AssessmentAttemptId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentAttempt> items = new List<AssessmentAttempt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentAttempt(reader));
        }

        return items;
    }

    private static AssessmentAttempt MapAssessmentAttempt(SqlDataReader reader)
    {
        return new AssessmentAttempt
        {
            AssessmentAttemptId = reader.GetInt64(0),
            AssessmentId = reader.GetInt64(1),
            CourseEnrollmentId = reader.GetInt64(2),
            AttemptNumber = reader.GetByte(3),
            StartedAt = reader.GetDateTime(4),
            SubmittedAt = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            Status = reader.GetString(6),
            TotalMarks = reader.IsDBNull(7) ? null : reader.GetDecimal(7),
            EarnedMarks = reader.IsDBNull(8) ? null : reader.GetDecimal(8),
            GradingStatus = reader.GetString(9),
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
