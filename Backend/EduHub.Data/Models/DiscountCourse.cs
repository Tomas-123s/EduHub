using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.DiscountCourses and provides ADO.NET operations for the table.
/// </summary>
public class DiscountCourse
{
    public long DiscountId { get; set; }

    public long CourseId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.DiscountCourses ordered by primary key.
    /// </summary>
    public static List<DiscountCourse> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT DiscountId, CourseId
            FROM dbo.DiscountCourses
            ORDER BY DiscountId, CourseId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<DiscountCourse> items = new List<DiscountCourse>();
        while (reader.Read())
        {
            items.Add(MapDiscountCourse(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static DiscountCourse? GetById(DatabaseConnectionFactory connectionFactory, long discountId, long courseId)
    {
        const string sql = @"
            SELECT DiscountId, CourseId
            FROM dbo.DiscountCourses
            WHERE DiscountId = @DiscountId AND CourseId = @CourseId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapDiscountCourse(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.DiscountCourses.
    /// </summary>
    public static bool Insert(DatabaseConnectionFactory connectionFactory, DiscountCourse entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.DiscountCourses (DiscountId, CourseId)
            VALUES (@DiscountId, @CourseId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, entity.DiscountId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long discountId, long courseId)
    {
        const string sql = @"
            DELETE FROM dbo.DiscountCourses
            WHERE DiscountId = @DiscountId AND CourseId = @CourseId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        return command.ExecuteNonQuery() > 0;
    }

    private static DiscountCourse MapDiscountCourse(SqlDataReader reader)
    {
        return new DiscountCourse
        {
            DiscountId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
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
