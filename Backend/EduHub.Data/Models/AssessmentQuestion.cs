using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentQuestions and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentQuestion
{
    public long AssessmentQuestionId { get; set; }

    public long AssessmentId { get; set; }

    public string QuestionType { get; set; } = string.Empty;

    public string QuestionText { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public decimal MaximumMarks { get; set; }

    public bool? TrueFalseCorrectAnswer { get; set; }

    /// <summary>
    /// Returns all rows from dbo.AssessmentQuestions ordered by primary key.
    /// </summary>
    public static async Task<List<AssessmentQuestion>> GetAllAsync(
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
    public static async Task<List<AssessmentQuestion>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<AssessmentQuestion>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionId, AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer
            FROM dbo.AssessmentQuestions
            ORDER BY AssessmentQuestionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<AssessmentQuestion> items = new List<AssessmentQuestion>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestion(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<AssessmentQuestion?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, assessmentQuestionId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<AssessmentQuestion?> GetByIdAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, assessmentQuestionId, cancellationToken);
    }

    private static async Task<AssessmentQuestion?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentQuestionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionId, AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer
            FROM dbo.AssessmentQuestions
            WHERE AssessmentQuestionId = @AssessmentQuestionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAssessmentQuestion(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentQuestions and returns the generated AssessmentQuestionId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        AssessmentQuestion entity, CancellationToken cancellationToken = default)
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
        AssessmentQuestion entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentQuestion entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentQuestions (AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer)
            OUTPUT INSERTED.AssessmentQuestionId
            VALUES (@AssessmentId, @QuestionType, @QuestionText, @SortOrder, @MaximumMarks, @TrueFalseCorrectAnswer);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@QuestionType", SqlDbType.NVarChar, entity.QuestionType, size: 20);
        AddParameter(command, "@QuestionText", SqlDbType.NVarChar, entity.QuestionText, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@MaximumMarks", SqlDbType.Decimal, entity.MaximumMarks, precision: 8, scale: 2);
        AddParameter(command, "@TrueFalseCorrectAnswer", SqlDbType.Bit, entity.TrueFalseCorrectAnswer);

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
        AssessmentQuestion entity, CancellationToken cancellationToken = default)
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
        AssessmentQuestion entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentQuestion entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentQuestions
            SET AssessmentId = @AssessmentId,
            QuestionType = @QuestionType,
            QuestionText = @QuestionText,
            SortOrder = @SortOrder,
            MaximumMarks = @MaximumMarks,
            TrueFalseCorrectAnswer = @TrueFalseCorrectAnswer
            WHERE AssessmentQuestionId = @AssessmentQuestionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@QuestionType", SqlDbType.NVarChar, entity.QuestionType, size: 20);
        AddParameter(command, "@QuestionText", SqlDbType.NVarChar, entity.QuestionText, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@MaximumMarks", SqlDbType.Decimal, entity.MaximumMarks, precision: 8, scale: 2);
        AddParameter(command, "@TrueFalseCorrectAnswer", SqlDbType.Bit, entity.TrueFalseCorrectAnswer);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, assessmentQuestionId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, assessmentQuestionId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentQuestionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentQuestions
            WHERE AssessmentQuestionId = @AssessmentQuestionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByAssessmentId query.
    /// </summary>
    public static async Task<List<AssessmentQuestion>> GetByAssessmentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionId, AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer
            FROM dbo.AssessmentQuestions
            WHERE AssessmentId = @AssessmentId
            ORDER BY SortOrder, AssessmentQuestionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentQuestion> items = new List<AssessmentQuestion>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestion(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByAssessmentId query inside an existing database transaction.
    /// </summary>
    public static async Task<List<AssessmentQuestion>> GetByAssessmentIdAsync(
        DatabaseTransaction transaction,
        long assessmentId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT AssessmentQuestionId, AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer
            FROM dbo.AssessmentQuestions
            WHERE AssessmentId = @AssessmentId
            ORDER BY SortOrder, AssessmentQuestionId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentQuestion> items = new List<AssessmentQuestion>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestion(reader));
        }

        return items;
    }

    private static AssessmentQuestion MapAssessmentQuestion(SqlDataReader reader)
    {
        return new AssessmentQuestion
        {
            AssessmentQuestionId = reader.GetInt64(0),
            AssessmentId = reader.GetInt64(1),
            QuestionType = reader.GetString(2),
            QuestionText = reader.GetString(3),
            SortOrder = reader.GetInt32(4),
            MaximumMarks = reader.GetDecimal(5),
            TrueFalseCorrectAnswer = reader.IsDBNull(6) ? null : reader.GetBoolean(6),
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
