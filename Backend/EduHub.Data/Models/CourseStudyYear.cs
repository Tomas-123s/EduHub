using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseStudyYears and provides ADO.NET operations for the table.
/// </summary>
public class CourseStudyYear
{
    public long CourseId { get; set; }

    public byte StudyYearId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseStudyYears ordered by primary key.
    /// </summary>
    public static List<CourseStudyYear> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CourseId, StudyYearId
            FROM dbo.CourseStudyYears
            ORDER BY CourseId, StudyYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<CourseStudyYear> items = new List<CourseStudyYear>();
        while (reader.Read())
        {
            items.Add(MapCourseStudyYear(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static CourseStudyYear? GetById(DatabaseConnectionFactory connectionFactory, long courseId, byte studyYearId)
    {
        const string sql = @"
            SELECT CourseId, StudyYearId
            FROM dbo.CourseStudyYears
            WHERE CourseId = @CourseId AND StudyYearId = @StudyYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCourseStudyYear(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseStudyYears.
    /// </summary>
    public static bool Insert(DatabaseConnectionFactory connectionFactory, CourseStudyYear entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseStudyYears (CourseId, StudyYearId)
            VALUES (@CourseId, @StudyYearId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, entity.StudyYearId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long courseId, byte studyYearId)
    {
        const string sql = @"
            DELETE FROM dbo.CourseStudyYears
            WHERE CourseId = @CourseId AND StudyYearId = @StudyYearId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        return command.ExecuteNonQuery() > 0;
    }

    private static CourseStudyYear MapCourseStudyYear(SqlDataReader reader)
    {
        return new CourseStudyYear
        {
            CourseId = reader.GetInt64(0),
            StudyYearId = reader.GetByte(1),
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
