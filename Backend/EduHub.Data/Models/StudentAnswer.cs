using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.StudentAnswers and provides ADO.NET operations for the table.
/// </summary>
public class StudentAnswer
{
    public long StudentAnswerId { get; set; }

    public long AssessmentAttemptId { get; set; }

    public long AssessmentQuestionId { get; set; }

    public long? SelectedOptionId { get; set; }

    public bool? BooleanAnswer { get; set; }

    public string? EssayText { get; set; }

    public decimal? EarnedMarks { get; set; }

    public bool? IsCorrect { get; set; }

    public string GradingStatus { get; set; } = "Pending";

    public string? TeacherFeedback { get; set; }

    public DateTime? GradedAt { get; set; }

    public long? GraderPersonId { get; set; }

    public string? GraderNameSnapshot { get; set; }

    /// <summary>
    /// Returns all rows from dbo.StudentAnswers ordered by primary key.
    /// </summary>
    public static List<StudentAnswer> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            ORDER BY StudentAnswerId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<StudentAnswer> items = new List<StudentAnswer>();
        while (reader.Read())
        {
            items.Add(MapStudentAnswer(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static StudentAnswer? GetById(DatabaseConnectionFactory connectionFactory, long studentAnswerId)
    {
        const string sql = @"
            SELECT StudentAnswerId, AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot
            FROM dbo.StudentAnswers
            WHERE StudentAnswerId = @StudentAnswerId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudentAnswerId", SqlDbType.BigInt, studentAnswerId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapStudentAnswer(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.StudentAnswers and returns the generated StudentAnswerId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, StudentAnswer entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudentAnswers (AssessmentAttemptId, AssessmentQuestionId, SelectedOptionId, BooleanAnswer, EssayText, EarnedMarks, IsCorrect, GradingStatus, TeacherFeedback, GradedAt, GraderPersonId, GraderNameSnapshot)
            OUTPUT INSERTED.StudentAnswerId
            VALUES (@AssessmentAttemptId, @AssessmentQuestionId, @SelectedOptionId, @BooleanAnswer, @EssayText, @EarnedMarks, @IsCorrect, @GradingStatus, @TeacherFeedback, @GradedAt, @GraderPersonId, @GraderNameSnapshot);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, entity.AssessmentAttemptId);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@SelectedOptionId", SqlDbType.BigInt, entity.SelectedOptionId);
        AddParameter(command, "@BooleanAnswer", SqlDbType.Bit, entity.BooleanAnswer);
        AddParameter(command, "@EssayText", SqlDbType.NVarChar, entity.EssayText, size: -1);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);
        AddParameter(command, "@TeacherFeedback", SqlDbType.NVarChar, entity.TeacherFeedback, size: -1);
        AddParameter(command, "@GradedAt", SqlDbType.DateTime2, entity.GradedAt);
        AddParameter(command, "@GraderPersonId", SqlDbType.BigInt, entity.GraderPersonId);
        AddParameter(command, "@GraderNameSnapshot", SqlDbType.NVarChar, entity.GraderNameSnapshot, size: 200);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, StudentAnswer entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudentAnswers
            SET AssessmentAttemptId = @AssessmentAttemptId,
            AssessmentQuestionId = @AssessmentQuestionId,
            SelectedOptionId = @SelectedOptionId,
            BooleanAnswer = @BooleanAnswer,
            EssayText = @EssayText,
            EarnedMarks = @EarnedMarks,
            IsCorrect = @IsCorrect,
            GradingStatus = @GradingStatus,
            TeacherFeedback = @TeacherFeedback,
            GradedAt = @GradedAt,
            GraderPersonId = @GraderPersonId,
            GraderNameSnapshot = @GraderNameSnapshot
            WHERE StudentAnswerId = @StudentAnswerId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentAttemptId", SqlDbType.BigInt, entity.AssessmentAttemptId);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@SelectedOptionId", SqlDbType.BigInt, entity.SelectedOptionId);
        AddParameter(command, "@BooleanAnswer", SqlDbType.Bit, entity.BooleanAnswer);
        AddParameter(command, "@EssayText", SqlDbType.NVarChar, entity.EssayText, size: -1);
        AddParameter(command, "@EarnedMarks", SqlDbType.Decimal, entity.EarnedMarks, precision: 8, scale: 2);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);
        AddParameter(command, "@GradingStatus", SqlDbType.NVarChar, entity.GradingStatus, size: 20);
        AddParameter(command, "@TeacherFeedback", SqlDbType.NVarChar, entity.TeacherFeedback, size: -1);
        AddParameter(command, "@GradedAt", SqlDbType.DateTime2, entity.GradedAt);
        AddParameter(command, "@GraderPersonId", SqlDbType.BigInt, entity.GraderPersonId);
        AddParameter(command, "@GraderNameSnapshot", SqlDbType.NVarChar, entity.GraderNameSnapshot, size: 200);
        AddParameter(command, "@StudentAnswerId", SqlDbType.BigInt, entity.StudentAnswerId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long studentAnswerId)
    {
        const string sql = @"
            DELETE FROM dbo.StudentAnswers
            WHERE StudentAnswerId = @StudentAnswerId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudentAnswerId", SqlDbType.BigInt, studentAnswerId);

        return command.ExecuteNonQuery() > 0;
    }

    private static StudentAnswer MapStudentAnswer(SqlDataReader reader)
    {
        return new StudentAnswer
        {
            StudentAnswerId = reader.GetInt64(0),
            AssessmentAttemptId = reader.GetInt64(1),
            AssessmentQuestionId = reader.GetInt64(2),
            SelectedOptionId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
            BooleanAnswer = reader.IsDBNull(4) ? null : reader.GetBoolean(4),
            EssayText = reader.IsDBNull(5) ? null : reader.GetString(5),
            EarnedMarks = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
            IsCorrect = reader.IsDBNull(7) ? null : reader.GetBoolean(7),
            GradingStatus = reader.GetString(8),
            TeacherFeedback = reader.IsDBNull(9) ? null : reader.GetString(9),
            GradedAt = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
            GraderPersonId = reader.IsDBNull(11) ? null : reader.GetInt64(11),
            GraderNameSnapshot = reader.IsDBNull(12) ? null : reader.GetString(12),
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
