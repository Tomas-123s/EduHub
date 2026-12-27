using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentQuestions and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentQuestion
{
    public long AssessmentQuestionId { get; set; }

    public long AssessmentId { get; set; }

    public string QuestionType { get; set; } = string.Empty;

    public string QuestionText { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public decimal MaximumMarks { get; set; }

    public bool? TrueFalseCorrectAnswer { get; set; }

    /// <summary>
    /// Returns all rows from dbo.AssessmentQuestions ordered by primary key.
    /// </summary>
    public static List<AssessmentQuestion> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT AssessmentQuestionId, AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer
            FROM dbo.AssessmentQuestions
            ORDER BY AssessmentQuestionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<AssessmentQuestion> items = new List<AssessmentQuestion>();
        while (reader.Read())
        {
            items.Add(MapAssessmentQuestion(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static AssessmentQuestion? GetById(DatabaseConnectionFactory connectionFactory, long assessmentQuestionId)
    {
        const string sql = @"
            SELECT AssessmentQuestionId, AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer
            FROM dbo.AssessmentQuestions
            WHERE AssessmentQuestionId = @AssessmentQuestionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapAssessmentQuestion(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentQuestions and returns the generated AssessmentQuestionId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, AssessmentQuestion entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentQuestions (AssessmentId, QuestionType, QuestionText, SortOrder, MaximumMarks, TrueFalseCorrectAnswer)
            OUTPUT INSERTED.AssessmentQuestionId
            VALUES (@AssessmentId, @QuestionType, @QuestionText, @SortOrder, @MaximumMarks, @TrueFalseCorrectAnswer);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@QuestionType", SqlDbType.NVarChar, entity.QuestionType, size: 20);
        AddParameter(command, "@QuestionText", SqlDbType.NVarChar, entity.QuestionText, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@MaximumMarks", SqlDbType.Decimal, entity.MaximumMarks, precision: 8, scale: 2);
        AddParameter(command, "@TrueFalseCorrectAnswer", SqlDbType.Bit, entity.TrueFalseCorrectAnswer);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, AssessmentQuestion entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentQuestions
            SET AssessmentId = @AssessmentId,
            QuestionType = @QuestionType,
            QuestionText = @QuestionText,
            SortOrder = @SortOrder,
            MaximumMarks = @MaximumMarks,
            TrueFalseCorrectAnswer = @TrueFalseCorrectAnswer
            WHERE AssessmentQuestionId = @AssessmentQuestionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);
        AddParameter(command, "@QuestionType", SqlDbType.NVarChar, entity.QuestionType, size: 20);
        AddParameter(command, "@QuestionText", SqlDbType.NVarChar, entity.QuestionText, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@MaximumMarks", SqlDbType.Decimal, entity.MaximumMarks, precision: 8, scale: 2);
        AddParameter(command, "@TrueFalseCorrectAnswer", SqlDbType.Bit, entity.TrueFalseCorrectAnswer);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long assessmentQuestionId)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentQuestions
            WHERE AssessmentQuestionId = @AssessmentQuestionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, assessmentQuestionId);

        return command.ExecuteNonQuery() > 0;
    }

    private static AssessmentQuestion MapAssessmentQuestion(SqlDataReader reader)
    {
        return new AssessmentQuestion
        {
            AssessmentQuestionId = reader.GetInt64(0),
            AssessmentId = reader.GetInt64(1),
            QuestionType = reader.GetString(2),
            QuestionText = reader.GetString(3),
            SortOrder = reader.GetInt32(4),
            MaximumMarks = reader.GetDecimal(5),
            TrueFalseCorrectAnswer = reader.IsDBNull(6) ? null : reader.GetBoolean(6),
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
