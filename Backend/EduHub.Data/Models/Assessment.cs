using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Assessments and provides ADO.NET operations for the table.
/// </summary>
public class Assessment
{
    public long AssessmentId { get; set; }

    public long CourseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string AssessmentType { get; set; } = string.Empty;

    public bool IsPublished { get; set; } = false;

    public byte MaximumAttempts { get; set; } = 1;

    public short? TimeLimitMinutes { get; set; }

    public bool RandomizeQuestions { get; set; } = false;

    public bool RandomizeOptions { get; set; } = false;

    public DateTime? AvailableAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public DateTime? CorrectAnswersRevealedAt { get; set; }

    public long? CorrectAnswersRevealedByPersonId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Assessments ordered by primary key.
    /// </summary>
    public static List<Assessment> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT AssessmentId, CourseId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId, CreatedAt, UpdatedAt
            FROM dbo.Assessments
            ORDER BY AssessmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Assessment> items = new List<Assessment>();
        while (reader.Read())
        {
            items.Add(MapAssessment(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static Assessment? GetById(DatabaseConnectionFactory connectionFactory, long assessmentId)
    {
        const string sql = @"
            SELECT AssessmentId, CourseId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId, CreatedAt, UpdatedAt
            FROM dbo.Assessments
            WHERE AssessmentId = @AssessmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapAssessment(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.Assessments and returns the generated AssessmentId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, Assessment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Assessments (CourseId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId)
            OUTPUT INSERTED.AssessmentId
            VALUES (@CourseId, @Title, @Description, @AssessmentType, @IsPublished, @MaximumAttempts, @TimeLimitMinutes, @RandomizeQuestions, @RandomizeOptions, @AvailableAt, @ClosedAt, @CorrectAnswersRevealedAt, @CorrectAnswersRevealedByPersonId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@AssessmentType", SqlDbType.NVarChar, entity.AssessmentType, size: 20);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@MaximumAttempts", SqlDbType.TinyInt, entity.MaximumAttempts);
        AddParameter(command, "@TimeLimitMinutes", SqlDbType.SmallInt, entity.TimeLimitMinutes);
        AddParameter(command, "@RandomizeQuestions", SqlDbType.Bit, entity.RandomizeQuestions);
        AddParameter(command, "@RandomizeOptions", SqlDbType.Bit, entity.RandomizeOptions);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);
        AddParameter(command, "@ClosedAt", SqlDbType.DateTime2, entity.ClosedAt);
        AddParameter(command, "@CorrectAnswersRevealedAt", SqlDbType.DateTime2, entity.CorrectAnswersRevealedAt);
        AddParameter(command, "@CorrectAnswersRevealedByPersonId", SqlDbType.BigInt, entity.CorrectAnswersRevealedByPersonId);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, Assessment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Assessments
            SET CourseId = @CourseId,
            Title = @Title,
            Description = @Description,
            AssessmentType = @AssessmentType,
            IsPublished = @IsPublished,
            MaximumAttempts = @MaximumAttempts,
            TimeLimitMinutes = @TimeLimitMinutes,
            RandomizeQuestions = @RandomizeQuestions,
            RandomizeOptions = @RandomizeOptions,
            AvailableAt = @AvailableAt,
            ClosedAt = @ClosedAt,
            CorrectAnswersRevealedAt = @CorrectAnswersRevealedAt,
            CorrectAnswersRevealedByPersonId = @CorrectAnswersRevealedByPersonId,
            UpdatedAt = SYSUTCDATETIME()
            WHERE AssessmentId = @AssessmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@AssessmentType", SqlDbType.NVarChar, entity.AssessmentType, size: 20);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@MaximumAttempts", SqlDbType.TinyInt, entity.MaximumAttempts);
        AddParameter(command, "@TimeLimitMinutes", SqlDbType.SmallInt, entity.TimeLimitMinutes);
        AddParameter(command, "@RandomizeQuestions", SqlDbType.Bit, entity.RandomizeQuestions);
        AddParameter(command, "@RandomizeOptions", SqlDbType.Bit, entity.RandomizeOptions);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);
        AddParameter(command, "@ClosedAt", SqlDbType.DateTime2, entity.ClosedAt);
        AddParameter(command, "@CorrectAnswersRevealedAt", SqlDbType.DateTime2, entity.CorrectAnswersRevealedAt);
        AddParameter(command, "@CorrectAnswersRevealedByPersonId", SqlDbType.BigInt, entity.CorrectAnswersRevealedByPersonId);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long assessmentId)
    {
        const string sql = @"
            DELETE FROM dbo.Assessments
            WHERE AssessmentId = @AssessmentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);

        return command.ExecuteNonQuery() > 0;
    }

    private static Assessment MapAssessment(SqlDataReader reader)
    {
        return new Assessment
        {
            AssessmentId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            AssessmentType = reader.GetString(4),
            IsPublished = reader.GetBoolean(5),
            MaximumAttempts = reader.GetByte(6),
            TimeLimitMinutes = reader.IsDBNull(7) ? null : reader.GetInt16(7),
            RandomizeQuestions = reader.GetBoolean(8),
            RandomizeOptions = reader.GetBoolean(9),
            AvailableAt = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
            ClosedAt = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
            CorrectAnswersRevealedAt = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
            CorrectAnswersRevealedByPersonId = reader.IsDBNull(13) ? null : reader.GetInt64(13),
            CreatedAt = reader.GetDateTime(14),
            UpdatedAt = reader.GetDateTime(15),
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
