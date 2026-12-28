using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Lessons and provides ADO.NET operations for the table.
/// </summary>
public class Lesson
{
    public long LessonId { get; set; }

    public long CourseSectionId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    public bool IsPublished { get; set; } = false;

    public DateTime? AvailableAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Lessons ordered by primary key.
    /// </summary>
    public static async Task<List<Lesson>> GetAllAsync(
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
    public static async Task<List<Lesson>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Lesson>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT LessonId, CourseSectionId, Title, Description, SortOrder, IsPublished, AvailableAt
            FROM dbo.Lessons
            ORDER BY LessonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Lesson> items = new List<Lesson>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapLesson(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<Lesson?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long lessonId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, lessonId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Lesson?> GetByIdAsync(
        DatabaseTransaction transaction,
        long lessonId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, lessonId, cancellationToken);
    }

    private static async Task<Lesson?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long lessonId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT LessonId, CourseSectionId, Title, Description, SortOrder, IsPublished, AvailableAt
            FROM dbo.Lessons
            WHERE LessonId = @LessonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, lessonId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapLesson(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.Lessons and returns the generated LessonId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        Lesson entity, CancellationToken cancellationToken = default)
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
        Lesson entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Lesson entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Lessons (CourseSectionId, Title, Description, SortOrder, IsPublished, AvailableAt)
            OUTPUT INSERTED.LessonId
            VALUES (@CourseSectionId, @Title, @Description, @SortOrder, @IsPublished, @AvailableAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);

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
        Lesson entity, CancellationToken cancellationToken = default)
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
        Lesson entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Lesson entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Lessons
            SET CourseSectionId = @CourseSectionId,
            Title = @Title,
            Description = @Description,
            SortOrder = @SortOrder,
            IsPublished = @IsPublished,
            AvailableAt = @AvailableAt
            WHERE LessonId = @LessonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, entity.LessonId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long lessonId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, lessonId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long lessonId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, lessonId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long lessonId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Lessons
            WHERE LessonId = @LessonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, lessonId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCourseSectionId query.
    /// </summary>
    public static async Task<List<Lesson>> GetByCourseSectionIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT LessonId, CourseSectionId, Title, Description, SortOrder, IsPublished, AvailableAt
            FROM dbo.Lessons
            WHERE CourseSectionId = @CourseSectionId
            ORDER BY SortOrder, LessonId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, courseSectionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Lesson> items = new List<Lesson>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapLesson(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the OrderUsed query.
    /// </summary>
    public static async Task<bool> OrderUsedAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId,
        int sortOrder,
        long? excludeLessonId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.Lessons
                WHERE CourseSectionId = @CourseSectionId AND SortOrder = @SortOrder AND (@ExcludeLessonId IS NULL OR LessonId <> @ExcludeLessonId)
            ) THEN 1 ELSE 0 END;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, courseSectionId);
        AddParameter(command, "@SortOrder", SqlDbType.Int, sortOrder);
        AddParameter(command, "@ExcludeLessonId", SqlDbType.BigInt, excludeLessonId);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null && result != DBNull.Value && Convert.ToInt32(result) == 1;
    }

    private static Lesson MapLesson(SqlDataReader reader)
    {
        return new Lesson
        {
            LessonId = reader.GetInt64(0),
            CourseSectionId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            SortOrder = reader.GetInt32(4),
            IsPublished = reader.GetBoolean(5),
            AvailableAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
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
