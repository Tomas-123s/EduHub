using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentQuestionImages and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentQuestionImage
{
    public long AssessmentQuestionImageId { get; set; }

    public long AssessmentQuestionId { get; set; }

    public byte[] ImageData { get; set; } = Array.Empty<byte>();

    public string ImageContentType { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.AssessmentQuestionImages ordered by primary key.
    /// </summary>
    public static async Task<List<AssessmentQuestionImage>> GetAllAsync(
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
    public static async Task<List<AssessmentQuestionImage>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<AssessmentQuestionImage>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionImageId, AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder, CreatedAt
            FROM dbo.AssessmentQuestionImages
            ORDER BY AssessmentQuestionImageId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<AssessmentQuestionImage> items = new List<AssessmentQuestionImage>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestionImage(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<AssessmentQuestionImage?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionImageId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, assessmentQuestionImageId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<AssessmentQuestionImage?> GetByIdAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionImageId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, assessmentQuestionImageId, cancellationToken);
    }

    private static async Task<AssessmentQuestionImage?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentQuestionImageId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionImageId, AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder, CreatedAt
            FROM dbo.AssessmentQuestionImages
            WHERE AssessmentQuestionImageId = @AssessmentQuestionImageId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionImageId", SqlDbType.BigInt, assessmentQuestionImageId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAssessmentQuestionImage(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentQuestionImages and returns the generated AssessmentQuestionImageId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        AssessmentQuestionImage entity, CancellationToken cancellationToken = default)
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
        AssessmentQuestionImage entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentQuestionImage entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentQuestionImages (AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder)
            OUTPUT INSERTED.AssessmentQuestionImageId
            VALUES (@AssessmentQuestionId, @ImageData, @ImageContentType, @OriginalFileName, @SortOrder);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@ImageData", SqlDbType.VarBinary, entity.ImageData, size: -1);
        AddParameter(command, "@ImageContentType", SqlDbType.NVarChar, entity.ImageContentType, size: 100);
        AddParameter(command, "@OriginalFileName", SqlDbType.NVarChar, entity.OriginalFileName, size: 255);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);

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
        AssessmentQuestionImage entity, CancellationToken cancellationToken = default)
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
        AssessmentQuestionImage entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AssessmentQuestionImage entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentQuestionImages
            SET AssessmentQuestionId = @AssessmentQuestionId,
            ImageData = @ImageData,
            ImageContentType = @ImageContentType,
            OriginalFileName = @OriginalFileName,
            SortOrder = @SortOrder
            WHERE AssessmentQuestionImageId = @AssessmentQuestionImageId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@ImageData", SqlDbType.VarBinary, entity.ImageData, size: -1);
        AddParameter(command, "@ImageContentType", SqlDbType.NVarChar, entity.ImageContentType, size: 100);
        AddParameter(command, "@OriginalFileName", SqlDbType.NVarChar, entity.OriginalFileName, size: 255);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@AssessmentQuestionImageId", SqlDbType.BigInt, entity.AssessmentQuestionImageId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionImageId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, assessmentQuestionImageId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionImageId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, assessmentQuestionImageId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentQuestionImageId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentQuestionImages
            WHERE AssessmentQuestionImageId = @AssessmentQuestionImageId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentQuestionImageId", SqlDbType.BigInt, assessmentQuestionImageId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByQuestionId query.
    /// </summary>
    public static async Task<List<AssessmentQuestionImage>> GetByQuestionIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentQuestionImageId, AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder, CreatedAt
            FROM dbo.AssessmentQuestionImages
            WHERE AssessmentQuestionId = @AssessmentQuestionId
            ORDER BY SortOrder, AssessmentQuestionImageId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentQuestionImage> items = new List<AssessmentQuestionImage>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestionImage(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByQuestionId query inside an existing database transaction.
    /// </summary>
    public static async Task<List<AssessmentQuestionImage>> GetByQuestionIdAsync(
        DatabaseTransaction transaction,
        long assessmentQuestionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT AssessmentQuestionImageId, AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder, CreatedAt
            FROM dbo.AssessmentQuestionImages
            WHERE AssessmentQuestionId = @AssessmentQuestionId
            ORDER BY SortOrder, AssessmentQuestionImageId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<AssessmentQuestionImage> items = new List<AssessmentQuestionImage>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessmentQuestionImage(reader));
        }

        return items;
    }

    private static AssessmentQuestionImage MapAssessmentQuestionImage(SqlDataReader reader)
    {
        return new AssessmentQuestionImage
        {
            AssessmentQuestionImageId = reader.GetInt64(0),
            AssessmentQuestionId = reader.GetInt64(1),
            ImageData = (byte[])reader.GetValue(2),
            ImageContentType = reader.GetString(3),
            OriginalFileName = reader.GetString(4),
            SortOrder = reader.GetInt32(5),
            CreatedAt = reader.GetDateTime(6),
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
