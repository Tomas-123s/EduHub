using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Courses and provides ADO.NET operations for the table.
/// </summary>
public class Course
{
    public long CourseId { get; set; }

    public long TeacherSpaceId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal OriginalPrice { get; set; }

    public bool IsPublished { get; set; } = false;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public bool IsDeleted { get; set; } = false;

    public DateTime? DeletedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Courses ordered by primary key.
    /// </summary>
    public static List<Course> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CourseId, TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, CreatedAt, UpdatedAt, IsDeleted, DeletedAt
            FROM dbo.Courses
            ORDER BY CourseId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Course> items = new List<Course>();
        while (reader.Read())
        {
            items.Add(MapCourse(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static Course? GetById(DatabaseConnectionFactory connectionFactory, long courseId)
    {
        const string sql = @"
            SELECT CourseId, TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, CreatedAt, UpdatedAt, IsDeleted, DeletedAt
            FROM dbo.Courses
            WHERE CourseId = @CourseId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCourse(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.Courses and returns the generated CourseId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, Course entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Courses (TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, IsDeleted, DeletedAt)
            OUTPUT INSERTED.CourseId
            VALUES (@TeacherSpaceId, @Title, @Description, @OriginalPrice, @IsPublished, @IsDeleted, @DeletedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@OriginalPrice", SqlDbType.Decimal, entity.OriginalPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@IsDeleted", SqlDbType.Bit, entity.IsDeleted);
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
    public static bool Update(DatabaseConnectionFactory connectionFactory, Course entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Courses
            SET TeacherSpaceId = @TeacherSpaceId,
            Title = @Title,
            Description = @Description,
            OriginalPrice = @OriginalPrice,
            IsPublished = @IsPublished,
            IsDeleted = @IsDeleted,
            DeletedAt = @DeletedAt,
            UpdatedAt = SYSUTCDATETIME()
            WHERE CourseId = @CourseId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@OriginalPrice", SqlDbType.Decimal, entity.OriginalPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@IsDeleted", SqlDbType.Bit, entity.IsDeleted);
        AddParameter(command, "@DeletedAt", SqlDbType.DateTime2, entity.DeletedAt);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long courseId)
    {
        const string sql = @"
            DELETE FROM dbo.Courses
            WHERE CourseId = @CourseId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        return command.ExecuteNonQuery() > 0;
    }

    private static Course MapCourse(SqlDataReader reader)
    {
        return new Course
        {
            CourseId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            OriginalPrice = reader.GetDecimal(4),
            IsPublished = reader.GetBoolean(5),
            CreatedAt = reader.GetDateTime(6),
            UpdatedAt = reader.GetDateTime(7),
            IsDeleted = reader.GetBoolean(8),
            DeletedAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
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
