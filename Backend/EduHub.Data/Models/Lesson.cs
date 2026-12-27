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
    public static List<Lesson> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT LessonId, CourseSectionId, Title, Description, SortOrder, IsPublished, AvailableAt
            FROM dbo.Lessons
            ORDER BY LessonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Lesson> items = new List<Lesson>();
        while (reader.Read())
        {
            items.Add(MapLesson(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static Lesson? GetById(DatabaseConnectionFactory connectionFactory, long lessonId)
    {
        const string sql = @"
            SELECT LessonId, CourseSectionId, Title, Description, SortOrder, IsPublished, AvailableAt
            FROM dbo.Lessons
            WHERE LessonId = @LessonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, lessonId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapLesson(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.Lessons and returns the generated LessonId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, Lesson entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Lessons (CourseSectionId, Title, Description, SortOrder, IsPublished, AvailableAt)
            OUTPUT INSERTED.LessonId
            VALUES (@CourseSectionId, @Title, @Description, @SortOrder, @IsPublished, @AvailableAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, Lesson entity)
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

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, entity.LessonId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long lessonId)
    {
        const string sql = @"
            DELETE FROM dbo.Lessons
            WHERE LessonId = @LessonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, lessonId);

        return command.ExecuteNonQuery() > 0;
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
