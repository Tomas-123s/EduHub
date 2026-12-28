using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentQuestionOptions and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentQuestionOption
{
    public long AssessmentQuestionOptionId { get; set; }

    public long AssessmentQuestionId { get; set; }

    public string OptionText { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsCorrect { get; set; } = false;

    /// <summary>
    /// Returns all rows from dbo.AssessmentQuestionOptions ordered by primary key.
    /// </summary>
    public static async Task<List<AssessmentQuestionOption>> GetAllAsync(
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
    public static async Task<List<AssessmentQuestionOption>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<AssessmentQuestionOption>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionOptionId, AssessmentQuestionId, OptionText, SortOrder, IsCorrect
            FROM dbo.AssessmentQuestionOptions
            ORDER BY AssessmentQuestionOptionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<AssessmentQuestionOption> items = new List<AssessmentQuestionOption>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestionOption(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<AssessmentQuestionOption?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionOptionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, assessmentQuestionOptionId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<AssessmentQuestionOption?> GetByIdAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionOptionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, assessmentQuestionOptionId, cancellationToken);
    }

    private static async Task<AssessmentQuestionOption?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentQuestionOptionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionOptionId, AssessmentQuestionId, OptionText, SortOrder, IsCorrect
            FROM dbo.AssessmentQuestionOptions
            WHERE AssessmentQuestionOptionId = @AssessmentQuestionOptionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionOptionId", SqlDbType.BigInt, assessmentQuestionOptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAssessmentQuestionOption(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentQuestionOptions and returns the generated AssessmentQuestionOptionId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        AssessmentQuestionOption entity, CancellationToken cancellationToken = default)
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
        AssessmentQuestionOption entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentQuestionOption entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentQuestionOptions (AssessmentQuestionId, OptionText, SortOrder, IsCorrect)
            OUTPUT INSERTED.AssessmentQuestionOptionId
            VALUES (@AssessmentQuestionId, @OptionText, @SortOrder, @IsCorrect);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@OptionText", SqlDbType.NVarChar, entity.OptionText, size: 1000);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);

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
        AssessmentQuestionOption entity, CancellationToken cancellationToken = default)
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
        AssessmentQuestionOption entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentQuestionOption entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentQuestionOptions
            SET AssessmentQuestionId = @AssessmentQuestionId,
            OptionText = @OptionText,
            SortOrder = @SortOrder,
            IsCorrect = @IsCorrect
            WHERE AssessmentQuestionOptionId = @AssessmentQuestionOptionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@OptionText", SqlDbType.NVarChar, entity.OptionText, size: 1000);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);
        AddParameter(command, "@AssessmentQuestionOptionId", SqlDbType.BigInt, entity.AssessmentQuestionOptionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionOptionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, assessmentQuestionOptionId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionOptionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, assessmentQuestionOptionId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentQuestionOptionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentQuestionOptions
            WHERE AssessmentQuestionOptionId = @AssessmentQuestionOptionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionOptionId", SqlDbType.BigInt, assessmentQuestionOptionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByQuestionId query.
    /// </summary>
    public static async Task<List<AssessmentQuestionOption>> GetByQuestionIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionOptionId, AssessmentQuestionId, OptionText, SortOrder, IsCorrect
            FROM dbo.AssessmentQuestionOptions
            WHERE AssessmentQuestionId = @AssessmentQuestionId
            ORDER BY SortOrder, AssessmentQuestionOptionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentQuestionOption> items = new List<AssessmentQuestionOption>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestionOption(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByQuestionId query inside an existing database transaction.
    /// </summary>
    public static async Task<List<AssessmentQuestionOption>> GetByQuestionIdAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT AssessmentQuestionOptionId, AssessmentQuestionId, OptionText, SortOrder, IsCorrect
            FROM dbo.AssessmentQuestionOptions
            WHERE AssessmentQuestionId = @AssessmentQuestionId
            ORDER BY SortOrder, AssessmentQuestionOptionId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentQuestionOption> items = new List<AssessmentQuestionOption>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestionOption(reader));
        }

        return items;
    }

    private static AssessmentQuestionOption MapAssessmentQuestionOption(SqlDataReader reader)
    {
        return new AssessmentQuestionOption
        {
            AssessmentQuestionOptionId = reader.GetInt64(0),
            AssessmentQuestionId = reader.GetInt64(1),
            OptionText = reader.GetString(2),
            SortOrder = reader.GetInt32(3),
            IsCorrect = reader.GetBoolean(4),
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
