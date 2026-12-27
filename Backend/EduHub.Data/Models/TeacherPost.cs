using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherPosts and provides ADO.NET operations for the table.
/// </summary>
public class TeacherPost
{
    public long TeacherPostId { get; set; }

    public long TeacherSpaceId { get; set; }

    public long CreatedByPersonId { get; set; }

    public string Content { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherPosts ordered by primary key.
    /// </summary>
    public static List<TeacherPost> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT TeacherPostId, TeacherSpaceId, CreatedByPersonId, Content, Audience, CreatedAt, UpdatedAt
            FROM dbo.TeacherPosts
            ORDER BY TeacherPostId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherPost> items = new List<TeacherPost>();
        while (reader.Read())
        {
            items.Add(MapTeacherPost(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherPost? GetById(DatabaseConnectionFactory connectionFactory, long teacherPostId)
    {
        const string sql = @"
            SELECT TeacherPostId, TeacherSpaceId, CreatedByPersonId, Content, Audience, CreatedAt, UpdatedAt
            FROM dbo.TeacherPosts
            WHERE TeacherPostId = @TeacherPostId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherPostId", SqlDbType.BigInt, teacherPostId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherPost(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherPosts and returns the generated TeacherPostId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, TeacherPost entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherPosts (TeacherSpaceId, CreatedByPersonId, Content, Audience)
            OUTPUT INSERTED.TeacherPostId
            VALUES (@TeacherSpaceId, @CreatedByPersonId, @Content, @Audience);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@CreatedByPersonId", SqlDbType.BigInt, entity.CreatedByPersonId);
        AddParameter(command, "@Content", SqlDbType.NVarChar, entity.Content, size: -1);
        AddParameter(command, "@Audience", SqlDbType.NVarChar, entity.Audience, size: 20);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, TeacherPost entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherPosts
            SET TeacherSpaceId = @TeacherSpaceId,
            CreatedByPersonId = @CreatedByPersonId,
            Content = @Content,
            Audience = @Audience,
            UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherPostId = @TeacherPostId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@CreatedByPersonId", SqlDbType.BigInt, entity.CreatedByPersonId);
        AddParameter(command, "@Content", SqlDbType.NVarChar, entity.Content, size: -1);
        AddParameter(command, "@Audience", SqlDbType.NVarChar, entity.Audience, size: 20);
        AddParameter(command, "@TeacherPostId", SqlDbType.BigInt, entity.TeacherPostId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long teacherPostId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherPosts
            WHERE TeacherPostId = @TeacherPostId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherPostId", SqlDbType.BigInt, teacherPostId);

        return command.ExecuteNonQuery() > 0;
    }

    private static TeacherPost MapTeacherPost(SqlDataReader reader)
    {
        return new TeacherPost
        {
            TeacherPostId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            CreatedByPersonId = reader.GetInt64(2),
            Content = reader.GetString(3),
            Audience = reader.GetString(4),
            CreatedAt = reader.GetDateTime(5),
            UpdatedAt = reader.GetDateTime(6),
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
