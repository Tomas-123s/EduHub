using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssessmentQuestionImages and provides ADO.NET operations for the table.
/// </summary>
public class AssessmentQuestionImage
{
    public long AssessmentQuestionImageId { get; set; }

    public long AssessmentQuestionId { get; set; }

    public byte[] ImageData { get; set; } = Array.Empty<byte>();

    public string ImageContentType { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public int SortOrder { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.AssessmentQuestionImages ordered by primary key.
    /// </summary>
    public static List<AssessmentQuestionImage> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT AssessmentQuestionImageId, AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder, CreatedAt
            FROM dbo.AssessmentQuestionImages
            ORDER BY AssessmentQuestionImageId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<AssessmentQuestionImage> items = new List<AssessmentQuestionImage>();
        while (reader.Read())
        {
            items.Add(MapAssessmentQuestionImage(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static AssessmentQuestionImage? GetById(DatabaseConnectionFactory connectionFactory, long assessmentQuestionImageId)
    {
        const string sql = @"
            SELECT AssessmentQuestionImageId, AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder, CreatedAt
            FROM dbo.AssessmentQuestionImages
            WHERE AssessmentQuestionImageId = @AssessmentQuestionImageId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionImageId", SqlDbType.BigInt, assessmentQuestionImageId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapAssessmentQuestionImage(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.AssessmentQuestionImages and returns the generated AssessmentQuestionImageId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, AssessmentQuestionImage entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssessmentQuestionImages (AssessmentQuestionId, ImageData, ImageContentType, OriginalFileName, SortOrder)
            OUTPUT INSERTED.AssessmentQuestionImageId
            VALUES (@AssessmentQuestionId, @ImageData, @ImageContentType, @OriginalFileName, @SortOrder);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@ImageData", SqlDbType.VarBinary, entity.ImageData, size: -1);
        AddParameter(command, "@ImageContentType", SqlDbType.NVarChar, entity.ImageContentType, size: 100);
        AddParameter(command, "@OriginalFileName", SqlDbType.NVarChar, entity.OriginalFileName, size: 255);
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
    public static bool Update(DatabaseConnectionFactory connectionFactory, AssessmentQuestionImage entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AssessmentQuestionImages
            SET AssessmentQuestionId = @AssessmentQuestionId,
            ImageData = @ImageData,
            ImageContentType = @ImageContentType,
            OriginalFileName = @OriginalFileName,
            SortOrder = @SortOrder
            WHERE AssessmentQuestionImageId = @AssessmentQuestionImageId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionId", SqlDbType.BigInt, entity.AssessmentQuestionId);
        AddParameter(command, "@ImageData", SqlDbType.VarBinary, entity.ImageData, size: -1);
        AddParameter(command, "@ImageContentType", SqlDbType.NVarChar, entity.ImageContentType, size: 100);
        AddParameter(command, "@OriginalFileName", SqlDbType.NVarChar, entity.OriginalFileName, size: 255);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@AssessmentQuestionImageId", SqlDbType.BigInt, entity.AssessmentQuestionImageId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long assessmentQuestionImageId)
    {
        const string sql = @"
            DELETE FROM dbo.AssessmentQuestionImages
            WHERE AssessmentQuestionImageId = @AssessmentQuestionImageId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@AssessmentQuestionImageId", SqlDbType.BigInt, assessmentQuestionImageId);

        return command.ExecuteNonQuery() > 0;
    }

    private static AssessmentQuestionImage MapAssessmentQuestionImage(SqlDataReader reader)
    {
        return new AssessmentQuestionImage
        {
            AssessmentQuestionImageId = reader.GetInt64(0),
            AssessmentQuestionId = reader.GetInt64(1),
            ImageData = (byte[])reader.GetValue(2),
            ImageContentType = reader.GetString(3),
            OriginalFileName = reader.GetString(4),
            SortOrder = reader.GetInt32(5),
            CreatedAt = reader.GetDateTime(6),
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
