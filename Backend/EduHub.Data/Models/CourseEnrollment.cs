using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseEnrollments and provides ADO.NET operations for the table.
/// </summary>
public class CourseEnrollment
{
    public long CourseEnrollmentId { get; set; }

    public long CourseId { get; set; }

    public long SpaceMemberId { get; set; }

    public string Mode { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public DateTime EnrolledAt { get; set; }

    public DateTime? EndedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseEnrollments ordered by primary key.
    /// </summary>
    public static List<CourseEnrollment> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            ORDER BY CourseEnrollmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<CourseEnrollment> items = new List<CourseEnrollment>();
        while (reader.Read())
        {
            items.Add(MapCourseEnrollment(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static CourseEnrollment? GetById(DatabaseConnectionFactory connectionFactory, long courseEnrollmentId)
    {
        const string sql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            WHERE CourseEnrollmentId = @CourseEnrollmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCourseEnrollment(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseEnrollments and returns the generated CourseEnrollmentId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, CourseEnrollment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseEnrollments (CourseId, SpaceMemberId, Mode, Status, EndedAt)
            OUTPUT INSERTED.CourseEnrollmentId
            VALUES (@CourseId, @SpaceMemberId, @Mode, @Status, @EndedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@Mode", SqlDbType.NVarChar, entity.Mode, size: 10);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, CourseEnrollment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CourseEnrollments
            SET CourseId = @CourseId,
            SpaceMemberId = @SpaceMemberId,
            Mode = @Mode,
            Status = @Status,
            EnrolledAt = @EnrolledAt,
            EndedAt = @EndedAt
            WHERE CourseEnrollmentId = @CourseEnrollmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@Mode", SqlDbType.NVarChar, entity.Mode, size: 10);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@EnrolledAt", SqlDbType.DateTime2, entity.EnrolledAt);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long courseEnrollmentId)
    {
        const string sql = @"
            DELETE FROM dbo.CourseEnrollments
            WHERE CourseEnrollmentId = @CourseEnrollmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        return command.ExecuteNonQuery() > 0;
    }

    private static CourseEnrollment MapCourseEnrollment(SqlDataReader reader)
    {
        return new CourseEnrollment
        {
            CourseEnrollmentId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            SpaceMemberId = reader.GetInt64(2),
            Mode = reader.GetString(3),
            Status = reader.GetString(4),
            EnrolledAt = reader.GetDateTime(5),
            EndedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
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
