using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.StudentAnswers and provides ADO.NET operations for the table.
/// </summary>
public class StudentAnswer
{
    public long StudentAnswerId { get; set; }

    public long AssessmentAttemptId { get; set; }

    public long AssessmentQuestionId { get; set; }

    public long? SelectedOptionId { get; set; }

    public bool? BooleanAnswer { get; set; }

    public string? EssayText { get; set; }

    public decimal? EarnedMarks { get; set; }

    public bool? IsCorrect { get; set; }

    public string GradingStatus { get; set; } = "Pending";

    public string? TeacherFeedback { get; set; }

    public DateTime? GradedAt { get; set; }

    public long? GraderPersonId { get; set; }

    public string? GraderNameSnapshot { get; set; }

    /// <summary>
    /// Returns all rows from dbo.StudentAnswers ordered by primary key.
    /// </summary>
    public static async Task<List<StudentAnswer>> GetAllAsync(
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
    public static async Task<List<StudentAnswer>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<StudentAnswer>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            ORDER BY StudentAnswerId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<StudentAnswer> items = new List<StudentAnswer>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentAnswer(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<StudentAnswer?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentAnswerId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, studentAnswerId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<StudentAnswer?> GetByIdAsync(
        DatabaseTransaction transaction,
        long studentAnswerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, studentAnswerId, cancellationToken);
    }

    private static async Task<StudentAnswer?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long studentAnswerId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            WHERE StudentAnswerId = @StudentAnswerId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudentAnswerId", SqlDbType.BigInt, studentAnswerId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapStudentAnswer(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.StudentAnswers and returns the generated StudentAnswerId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        StudentAnswer entity, CancellationToken cancellationToken = default)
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
        StudentAnswer entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudentAnswer entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudentAnswers (AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot)
            OUTPUT INSERTED.StudentAnswerId
            VALUES (@AssessmentAttemptId, @AssessmentQuestionId, @SelectedOptionId, @BooleanAnswer, @EssayText, @EarnedMarks, @IsCorrect, @GradingStatus, @TeacherFeedback, @GradedAt, @GraderPersonId, @GraderNameSnapshot);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, entity.AssessmentAttemptId);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@SelectedOptionId", SqlDbType.BigInt, entity.SelectedOptionId);
        AddParameter(command, "@BooleanAnswer", SqlDbType.Bit, entity.BooleanAnswer);
        AddParameter(command, "@EssayText", SqlDbType.NVarChar, entity.EssayText, size: -1);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);
        AddParameter(command, "@TeacherFeedback", SqlDbType.NVarChar, entity.TeacherFeedback, size: -1);
        AddParameter(command, "@GradedAt", SqlDbType.DateTime2, entity.GradedAt);
        AddParameter(command, "@GraderPersonId", SqlDbType.BigInt, entity.GraderPersonId);
        AddParameter(command, "@GraderNameSnapshot", SqlDbType.NVarChar, entity.GraderNameSnapshot, size: 200);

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
        StudentAnswer entity, CancellationToken cancellationToken = default)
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
        StudentAnswer entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudentAnswer entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudentAnswers
            SET AssessmentAttemptId = @AssessmentAttemptId,
            AssessmentQuestionId = @AssessmentQuestionId,
            SelectedOptionId = @SelectedOptionId,
            BooleanAnswer = @BooleanAnswer,
            EssayText = @EssayText,
            EarnedMarks = @EarnedMarks,
            IsCorrect = @IsCorrect,
            GradingStatus = @GradingStatus,
            TeacherFeedback = @TeacherFeedback,
            GradedAt = @GradedAt,
            GraderPersonId = @GraderPersonId,
            GraderNameSnapshot = @GraderNameSnapshot
            WHERE StudentAnswerId = @StudentAnswerId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, entity.AssessmentAttemptId);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@SelectedOptionId", SqlDbType.BigInt, entity.SelectedOptionId);
        AddParameter(command, "@BooleanAnswer", SqlDbType.Bit, entity.BooleanAnswer);
        AddParameter(command, "@EssayText", SqlDbType.NVarChar, entity.EssayText, size: -1);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);
        AddParameter(command, "@TeacherFeedback", SqlDbType.NVarChar, entity.TeacherFeedback, size: -1);
        AddParameter(command, "@GradedAt", SqlDbType.DateTime2, entity.GradedAt);
        AddParameter(command, "@GraderPersonId", SqlDbType.BigInt, entity.GraderPersonId);
        AddParameter(command, "@GraderNameSnapshot", SqlDbType.NVarChar, entity.GraderNameSnapshot, size: 200);
        AddParameter(command, "@StudentAnswerId", SqlDbType.BigInt, entity.StudentAnswerId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentAnswerId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, studentAnswerId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long studentAnswerId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, studentAnswerId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long studentAnswerId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.StudentAnswers
            WHERE StudentAnswerId = @StudentAnswerId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudentAnswerId", SqlDbType.BigInt, studentAnswerId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByAttemptId query.
    /// </summary>
    public static async Task<List<StudentAnswer>> GetByAttemptIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentAttemptId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            WHERE AssessmentAttemptId = @AssessmentAttemptId
            ORDER BY StudentAnswerId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, assessmentAttemptId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<StudentAnswer> items = new List<StudentAnswer>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentAnswer(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByAttemptId query inside an existing database transaction.
    /// </summary>
    public static async Task<List<StudentAnswer>> GetByAttemptIdAsync(
        DatabaseTransaction transaction,
        long assessmentAttemptId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            WHERE AssessmentAttemptId = @AssessmentAttemptId
            ORDER BY StudentAnswerId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, assessmentAttemptId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<StudentAnswer> items = new List<StudentAnswer>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentAnswer(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByQuestionId query.
    /// </summary>
    public static async Task<List<StudentAnswer>> GetByQuestionIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            WHERE AssessmentQuestionId = @AssessmentQuestionId
            ORDER BY StudentAnswerId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<StudentAnswer> items = new List<StudentAnswer>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentAnswer(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByQuestionId query inside an existing database transaction.
    /// </summary>
    public static async Task<List<StudentAnswer>> GetByQuestionIdAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            WHERE AssessmentQuestionId = @AssessmentQuestionId
            ORDER BY StudentAnswerId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<StudentAnswer> items = new List<StudentAnswer>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentAnswer(reader));
        }

        return items;
    }

    private static StudentAnswer MapStudentAnswer(SqlDataReader reader)
    {
        return new StudentAnswer
        {
            StudentAnswerId = reader.GetInt64(0),
            AssessmentAttemptId = reader.GetInt64(1),
            AssessmentQuestionId = reader.GetInt64(2),
            SelectedOptionId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
            BooleanAnswer = reader.IsDBNull(4) ? null : reader.GetBoolean(4),
            EssayText = reader.IsDBNull(5) ? null : reader.GetString(5),
            EarnedMarks = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
            IsCorrect = reader.IsDBNull(7) ? null : reader.GetBoolean(7),
            GradingStatus = reader.GetString(8),
            TeacherFeedback = reader.IsDBNull(9) ? null : reader.GetString(9),
            GradedAt = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
            GraderPersonId = reader.IsDBNull(11) ? null : reader.GetInt64(11),
            GraderNameSnapshot = reader.IsDBNull(12) ? null : reader.GetString(12),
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
