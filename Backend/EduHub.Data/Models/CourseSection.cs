using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseSections and provides ADO.NET operations for the table.
/// </summary>
public class CourseSection
{
    public long CourseSectionId { get; set; }

    public long CourseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseSections ordered by primary key.
    /// </summary>
    public static List<CourseSection> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CourseSectionId, CourseId, Title, Description, SortOrder
            FROM dbo.CourseSections
            ORDER BY CourseSectionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<CourseSection> items = new List<CourseSection>();
        while (reader.Read())
        {
            items.Add(MapCourseSection(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static CourseSection? GetById(DatabaseConnectionFactory connectionFactory, long courseSectionId)
    {
        const string sql = @"
            SELECT CourseSectionId, CourseId, Title, Description, SortOrder
            FROM dbo.CourseSections
            WHERE CourseSectionId = @CourseSectionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, courseSectionId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCourseSection(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseSections and returns the generated CourseSectionId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, CourseSection entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseSections (CourseId, Title, Description, SortOrder)
            OUTPUT INSERTED.CourseSectionId
            VALUES (@CourseId, @Title, @Description, @SortOrder);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, CourseSection entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CourseSections
            SET CourseId = @CourseId,
            Title = @Title,
            Description = @Description,
            SortOrder = @SortOrder
            WHERE CourseSectionId = @CourseSectionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long courseSectionId)
    {
        const string sql = @"
            DELETE FROM dbo.CourseSections
            WHERE CourseSectionId = @CourseSectionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, courseSectionId);

        return command.ExecuteNonQuery() > 0;
    }

    private static CourseSection MapCourseSection(SqlDataReader reader)
    {
        return new CourseSection
        {
            CourseSectionId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            SortOrder = reader.GetInt32(4),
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
