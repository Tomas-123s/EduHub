using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Videos and provides ADO.NET operations for the table.
/// </summary>
public class Video
{
    public long VideoId { get; set; }

    public long LessonId { get; set; }

    public string? ProviderVideoId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string ProcessingStatus { get; set; } = "Pending";

    public decimal? ProviderStorageGB { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? DeleteRequestedAt { get; set; }

    public int DeleteAttemptCount { get; set; } = 0;

    public DateTime? LastDeleteAttemptAt { get; set; }

    public string? LastDeleteError { get; set; }

    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Videos ordered by primary key.
    /// </summary>
    public static async Task<List<Video>> GetAllAsync(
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
    public static async Task<List<Video>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Video>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT VideoId, LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, CreatedAt, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt
            FROM dbo.Videos
            ORDER BY VideoId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Video> items = new List<Video>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapVideo(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<Video?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long videoId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, videoId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Video?> GetByIdAsync(
        DatabaseTransaction transaction,
        long videoId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, videoId, cancellationToken);
    }

    private static async Task<Video?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long videoId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT VideoId, LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, CreatedAt, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt
            FROM dbo.Videos
            WHERE VideoId = @VideoId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@VideoId", SqlDbType.BigInt, videoId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapVideo(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.Videos and returns the generated VideoId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        Video entity, CancellationToken cancellationToken = default)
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
        Video entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Video entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Videos (LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt)
            OUTPUT INSERTED.VideoId
            VALUES (@LessonId, @ProviderVideoId, @Title, @ProcessingStatus, @ProviderStorageGB, @DeleteRequestedAt, @DeleteAttemptCount, @LastDeleteAttemptAt, @LastDeleteError, @DeletedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, entity.LessonId);
        AddParameter(command, "@ProviderVideoId", SqlDbType.NVarChar, entity.ProviderVideoId, size: 150);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@ProcessingStatus", SqlDbType.NVarChar, entity.ProcessingStatus, size: 20);
        AddParameter(command, "@ProviderStorageGB", SqlDbType.Decimal, entity.ProviderStorageGB, precision: 12, scale: 3);
        AddParameter(command, "@DeleteRequestedAt", SqlDbType.DateTime2, entity.DeleteRequestedAt);
        AddParameter(command, "@DeleteAttemptCount", SqlDbType.Int, entity.DeleteAttemptCount);
        AddParameter(command, "@LastDeleteAttemptAt", SqlDbType.DateTime2, entity.LastDeleteAttemptAt);
        AddParameter(command, "@LastDeleteError", SqlDbType.NVarChar, entity.LastDeleteError, size: 1000);
        AddParameter(command, "@DeletedAt", SqlDbType.DateTime2, entity.DeletedAt);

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
        Video entity, CancellationToken cancellationToken = default)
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
        Video entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Video entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Videos
            SET LessonId = @LessonId,
            ProviderVideoId = @ProviderVideoId,
            Title = @Title,
            ProcessingStatus = @ProcessingStatus,
            ProviderStorageGB = @ProviderStorageGB,
            DeleteRequestedAt = @DeleteRequestedAt,
            DeleteAttemptCount = @DeleteAttemptCount,
            LastDeleteAttemptAt = @LastDeleteAttemptAt,
            LastDeleteError = @LastDeleteError,
            DeletedAt = @DeletedAt
            WHERE VideoId = @VideoId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, entity.LessonId);
        AddParameter(command, "@ProviderVideoId", SqlDbType.NVarChar, entity.ProviderVideoId, size: 150);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@ProcessingStatus", SqlDbType.NVarChar, entity.ProcessingStatus, size: 20);
        AddParameter(command, "@ProviderStorageGB", SqlDbType.Decimal, entity.ProviderStorageGB, precision: 12, scale: 3);
        AddParameter(command, "@DeleteRequestedAt", SqlDbType.DateTime2, entity.DeleteRequestedAt);
        AddParameter(command, "@DeleteAttemptCount", SqlDbType.Int, entity.DeleteAttemptCount);
        AddParameter(command, "@LastDeleteAttemptAt", SqlDbType.DateTime2, entity.LastDeleteAttemptAt);
        AddParameter(command, "@LastDeleteError", SqlDbType.NVarChar, entity.LastDeleteError, size: 1000);
        AddParameter(command, "@DeletedAt", SqlDbType.DateTime2, entity.DeletedAt);
        AddParameter(command, "@VideoId", SqlDbType.BigInt, entity.VideoId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long videoId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, videoId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long videoId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, videoId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long videoId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Videos
            WHERE VideoId = @VideoId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@VideoId", SqlDbType.BigInt, videoId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByLessonId query.
    /// </summary>
    public static async Task<List<Video>> GetByLessonIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long lessonId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT VideoId, LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, CreatedAt, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt
            FROM dbo.Videos
            WHERE LessonId = @LessonId
            ORDER BY VideoId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, lessonId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Video> items = new List<Video>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapVideo(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns active videos belonging to courses in a TeacherSpace.
    /// </summary>
    public static async Task<List<Video>> GetActiveByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT VideoId, LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, CreatedAt, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt
            FROM dbo.Videos
            WHERE LessonId IN (SELECT l.LessonId FROM dbo.Lessons l INNER JOIN dbo.CourseSections s ON s.CourseSectionId = l.CourseSectionId INNER JOIN dbo.Courses c ON c.CourseId = s.CourseId WHERE c.TeacherSpaceId = @TeacherSpaceId) AND ProcessingStatus IN (N'Pending', N'Processing', N'Ready')
            ORDER BY VideoId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Video> items = new List<Video>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapVideo(reader));
        }

        return items;
    }

    private static Video MapVideo(SqlDataReader reader)
    {
        return new Video
        {
            VideoId = reader.GetInt64(0),
            LessonId = reader.GetInt64(1),
            ProviderVideoId = reader.IsDBNull(2) ? null : reader.GetString(2),
            Title = reader.GetString(3),
            ProcessingStatus = reader.GetString(4),
            ProviderStorageGB = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
            CreatedAt = reader.GetDateTime(6),
            DeleteRequestedAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
            DeleteAttemptCount = reader.GetInt32(8),
            LastDeleteAttemptAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
            LastDeleteError = reader.IsDBNull(10) ? null : reader.GetString(10),
            DeletedAt = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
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
