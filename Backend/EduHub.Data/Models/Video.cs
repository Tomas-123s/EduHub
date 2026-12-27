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
    public static List<Video> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT VideoId, LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, CreatedAt, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt
            FROM dbo.Videos
            ORDER BY VideoId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Video> items = new List<Video>();
        while (reader.Read())
        {
            items.Add(MapVideo(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static Video? GetById(DatabaseConnectionFactory connectionFactory, long videoId)
    {
        const string sql = @"
            SELECT VideoId, LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, CreatedAt, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt
            FROM dbo.Videos
            WHERE VideoId = @VideoId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@VideoId", SqlDbType.BigInt, videoId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapVideo(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.Videos and returns the generated VideoId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, Video entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Videos (LessonId, ProviderVideoId, Title, ProcessingStatus, ProviderStorageGB, DeleteRequestedAt, DeleteAttemptCount, LastDeleteAttemptAt, LastDeleteError, DeletedAt)
            OUTPUT INSERTED.VideoId
            VALUES (@LessonId, @ProviderVideoId, @Title, @ProcessingStatus, @ProviderStorageGB, @DeleteRequestedAt, @DeleteAttemptCount, @LastDeleteAttemptAt, @LastDeleteError, @DeletedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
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
    public static bool Update(DatabaseConnectionFactory connectionFactory, Video entity)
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

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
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

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long videoId)
    {
        const string sql = @"
            DELETE FROM dbo.Videos
            WHERE VideoId = @VideoId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@VideoId", SqlDbType.BigInt, videoId);

        return command.ExecuteNonQuery() > 0;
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
