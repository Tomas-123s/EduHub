using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentAttempts and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentAttempt
{
    public long AssessmentAttemptId { get; set; }

    public long AssessmentId { get; set; }

    public long CourseEnrollmentId { get; set; }

    public byte AttemptNumber { get; set; } = 1;

    public DateTime StartedAt { get; set; }

    public DateTime? SubmittedAt { get; set; }

    public string Status { get; set; } = "InProgress";

    public decimal? TotalMarks { get; set; }

    public decimal? EarnedMarks { get; set; }

    public string GradingStatus { get; set; } = "NotStarted";

    /// <summary>
    /// Returns all rows from dbo.AssessmentAttempts ordered by primary key.
    /// </summary>
    public static List<AssessmentAttempt> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            ORDER BY AssessmentAttemptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<AssessmentAttempt> items = new List<AssessmentAttempt>();
        while (reader.Read())
        {
            items.Add(MapAssessmentAttempt(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static AssessmentAttempt? GetById(DatabaseConnectionFactory connectionFactory, long assessmentAttemptId)
    {
        const string sql = @"
            SELECT AssessmentAttemptId, AssessmentId, CourseEnrollmentId, AttemptNumber, StartedAt, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus
            FROM dbo.AssessmentAttempts
            WHERE AssessmentAttemptId = @AssessmentAttemptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, assessmentAttemptId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapAssessmentAttempt(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentAttempts and returns the generated AssessmentAttemptId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, AssessmentAttempt entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentAttempts (AssessmentId, CourseEnrollmentId, AttemptNumber, SubmittedAt, Status, TotalMarks, EarnedMarks, GradingStatus)
            OUTPUT INSERTED.AssessmentAttemptId
            VALUES (@AssessmentId, @CourseEnrollmentId, @AttemptNumber, @SubmittedAt, @Status, @TotalMarks, @EarnedMarks, @GradingStatus);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);
        AddParameter(command, "@AttemptNumber", SqlDbType.TinyInt, entity.AttemptNumber);
        AddParameter(command, "@SubmittedAt", SqlDbType.DateTime2, entity.SubmittedAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TotalMarks", SqlDbType.Decimal, entity.TotalMarks, precision: 8, scale: 2);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, AssessmentAttempt entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentAttempts
            SET AssessmentId = @AssessmentId,
            CourseEnrollmentId = @CourseEnrollmentId,
            AttemptNumber = @AttemptNumber,
            StartedAt = @StartedAt,
            SubmittedAt = @SubmittedAt,
            Status = @Status,
            TotalMarks = @TotalMarks,
            EarnedMarks = @EarnedMarks,
            GradingStatus = @GradingStatus
            WHERE AssessmentAttemptId = @AssessmentAttemptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);
        AddParameter(command, "@AttemptNumber", SqlDbType.TinyInt, entity.AttemptNumber);
        AddParameter(command, "@StartedAt", SqlDbType.DateTime2, entity.StartedAt);
        AddParameter(command, "@SubmittedAt", SqlDbType.DateTime2, entity.SubmittedAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TotalMarks", SqlDbType.Decimal, entity.TotalMarks, precision: 8, scale: 2);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, entity.AssessmentAttemptId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long assessmentAttemptId)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentAttempts
            WHERE AssessmentAttemptId = @AssessmentAttemptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, assessmentAttemptId);

        return command.ExecuteNonQuery() > 0;
    }

    private static AssessmentAttempt MapAssessmentAttempt(SqlDataReader reader)
    {
        return new AssessmentAttempt
        {
            AssessmentAttemptId = reader.GetInt64(0),
            AssessmentId = reader.GetInt64(1),
            CourseEnrollmentId = reader.GetInt64(2),
            AttemptNumber = reader.GetByte(3),
            StartedAt = reader.GetDateTime(4),
            SubmittedAt = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
            Status = reader.GetString(6),
            TotalMarks = reader.IsDBNull(7) ? null : reader.GetDecimal(7),
            EarnedMarks = reader.IsDBNull(8) ? null : reader.GetDecimal(8),
            GradingStatus = reader.GetString(9),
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
