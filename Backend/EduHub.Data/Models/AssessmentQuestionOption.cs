using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentQuestionOptions and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentQuestionOption
{
    public long AssessmentQuestionOptionId { get; set; }

    public long AssessmentQuestionId { get; set; }

    public string OptionText { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public bool IsCorrect { get; set; } = false;

    /// <summary>
    /// Returns all rows from dbo.AssessmentQuestionOptions ordered by primary key.
    /// </summary>
    public static List<AssessmentQuestionOption> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT AssessmentQuestionOptionId, AssessmentQuestionId, OptionText, SortOrder, IsCorrect
            FROM dbo.AssessmentQuestionOptions
            ORDER BY AssessmentQuestionOptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<AssessmentQuestionOption> items = new List<AssessmentQuestionOption>();
        while (reader.Read())
        {
            items.Add(MapAssessmentQuestionOption(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static AssessmentQuestionOption? GetById(DatabaseConnectionFactory connectionFactory, long assessmentQuestionOptionId)
    {
        const string sql = @"
            SELECT AssessmentQuestionOptionId, AssessmentQuestionId, OptionText, SortOrder, IsCorrect
            FROM dbo.AssessmentQuestionOptions
            WHERE AssessmentQuestionOptionId = @AssessmentQuestionOptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionOptionId", SqlDbType.BigInt, assessmentQuestionOptionId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapAssessmentQuestionOption(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentQuestionOptions and returns the generated AssessmentQuestionOptionId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, AssessmentQuestionOption entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentQuestionOptions (AssessmentQuestionId, OptionText, SortOrder, IsCorrect)
            OUTPUT INSERTED.AssessmentQuestionOptionId
            VALUES (@AssessmentQuestionId, @OptionText, @SortOrder, @IsCorrect);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@OptionText", SqlDbType.NVarChar, entity.OptionText, size: 1000);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, AssessmentQuestionOption entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentQuestionOptions
            SET AssessmentQuestionId = @AssessmentQuestionId,
            OptionText = @OptionText,
            SortOrder = @SortOrder,
            IsCorrect = @IsCorrect
            WHERE AssessmentQuestionOptionId = @AssessmentQuestionOptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@OptionText", SqlDbType.NVarChar, entity.OptionText, size: 1000);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@IsCorrect", SqlDbType.Bit, entity.IsCorrect);
        AddParameter(command, "@AssessmentQuestionOptionId", SqlDbType.BigInt, entity.AssessmentQuestionOptionId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long assessmentQuestionOptionId)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentQuestionOptions
            WHERE AssessmentQuestionOptionId = @AssessmentQuestionOptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionOptionId", SqlDbType.BigInt, assessmentQuestionOptionId);

        return command.ExecuteNonQuery() > 0;
    }

    private static AssessmentQuestionOption MapAssessmentQuestionOption(SqlDataReader reader)
    {
        return new AssessmentQuestionOption
        {
            AssessmentQuestionOptionId = reader.GetInt64(0),
            AssessmentQuestionId = reader.GetInt64(1),
            OptionText = reader.GetString(2),
            SortOrder = reader.GetInt32(3),
            IsCorrect = reader.GetBoolean(4),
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
