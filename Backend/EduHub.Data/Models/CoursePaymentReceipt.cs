using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CoursePaymentReceipts and provides ADO.NET operations for the table.
/// </summary>
public class CoursePaymentReceipt
{
    public long CoursePaymentReceiptId { get; set; }

    public long CoursePaymentId { get; set; }

    public byte[]? ImageData { get; set; }

    public string ImageContentType { get; set; } = string.Empty;

    public string OriginalFileName { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public DateTime SubmittedAt { get; set; }

    public long? ReviewedByPersonId { get; set; }

    public string? ReviewerNameSnapshot { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? ReviewNotes { get; set; }

    public DateTime? ImageDeleteAfter { get; set; }

    public DateTime? ImageDeletedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CoursePaymentReceipts ordered by primary key.
    /// </summary>
    public static List<CoursePaymentReceipt> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CoursePaymentReceiptId, CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.CoursePaymentReceipts
            ORDER BY CoursePaymentReceiptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<CoursePaymentReceipt> items = new List<CoursePaymentReceipt>();
        while (reader.Read())
        {
            items.Add(MapCoursePaymentReceipt(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static CoursePaymentReceipt? GetById(DatabaseConnectionFactory connectionFactory, long coursePaymentReceiptId)
    {
        const string sql = @"
            SELECT CoursePaymentReceiptId, CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.CoursePaymentReceipts
            WHERE CoursePaymentReceiptId = @CoursePaymentReceiptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CoursePaymentReceiptId", SqlDbType.BigInt, coursePaymentReceiptId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCoursePaymentReceipt(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.CoursePaymentReceipts and returns the generated CoursePaymentReceiptId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, CoursePaymentReceipt entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CoursePaymentReceipts (CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt)
            OUTPUT INSERTED.CoursePaymentReceiptId
            VALUES (@CoursePaymentId, @ImageData, @ImageContentType, @OriginalFileName, @Status, @ReviewedByPersonId, @ReviewerNameSnapshot, @ReviewedAt, @ReviewNotes, @ImageDeleteAfter, @ImageDeletedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CoursePaymentId", SqlDbType.BigInt, entity.CoursePaymentId);
        AddParameter(command, "@ImageData", SqlDbType.VarBinary, entity.ImageData, size: -1);
        AddParameter(command, "@ImageContentType", SqlDbType.NVarChar, entity.ImageContentType, size: 100);
        AddParameter(command, "@OriginalFileName", SqlDbType.NVarChar, entity.OriginalFileName, size: 255);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ReviewedByPersonId", SqlDbType.BigInt, entity.ReviewedByPersonId);
        AddParameter(command, "@ReviewerNameSnapshot", SqlDbType.NVarChar, entity.ReviewerNameSnapshot, size: 200);
        AddParameter(command, "@ReviewedAt", SqlDbType.DateTime2, entity.ReviewedAt);
        AddParameter(command, "@ReviewNotes", SqlDbType.NVarChar, entity.ReviewNotes, size: 1000);
        AddParameter(command, "@ImageDeleteAfter", SqlDbType.DateTime2, entity.ImageDeleteAfter);
        AddParameter(command, "@ImageDeletedAt", SqlDbType.DateTime2, entity.ImageDeletedAt);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, CoursePaymentReceipt entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CoursePaymentReceipts
            SET CoursePaymentId = @CoursePaymentId,
            ImageData = @ImageData,
            ImageContentType = @ImageContentType,
            OriginalFileName = @OriginalFileName,
            Status = @Status,
            SubmittedAt = @SubmittedAt,
            ReviewedByPersonId = @ReviewedByPersonId,
            ReviewerNameSnapshot = @ReviewerNameSnapshot,
            ReviewedAt = @ReviewedAt,
            ReviewNotes = @ReviewNotes,
            ImageDeleteAfter = @ImageDeleteAfter,
            ImageDeletedAt = @ImageDeletedAt
            WHERE CoursePaymentReceiptId = @CoursePaymentReceiptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CoursePaymentId", SqlDbType.BigInt, entity.CoursePaymentId);
        AddParameter(command, "@ImageData", SqlDbType.VarBinary, entity.ImageData, size: -1);
        AddParameter(command, "@ImageContentType", SqlDbType.NVarChar, entity.ImageContentType, size: 100);
        AddParameter(command, "@OriginalFileName", SqlDbType.NVarChar, entity.OriginalFileName, size: 255);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@SubmittedAt", SqlDbType.DateTime2, entity.SubmittedAt);
        AddParameter(command, "@ReviewedByPersonId", SqlDbType.BigInt, entity.ReviewedByPersonId);
        AddParameter(command, "@ReviewerNameSnapshot", SqlDbType.NVarChar, entity.ReviewerNameSnapshot, size: 200);
        AddParameter(command, "@ReviewedAt", SqlDbType.DateTime2, entity.ReviewedAt);
        AddParameter(command, "@ReviewNotes", SqlDbType.NVarChar, entity.ReviewNotes, size: 1000);
        AddParameter(command, "@ImageDeleteAfter", SqlDbType.DateTime2, entity.ImageDeleteAfter);
        AddParameter(command, "@ImageDeletedAt", SqlDbType.DateTime2, entity.ImageDeletedAt);
        AddParameter(command, "@CoursePaymentReceiptId", SqlDbType.BigInt, entity.CoursePaymentReceiptId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long coursePaymentReceiptId)
    {
        const string sql = @"
            DELETE FROM dbo.CoursePaymentReceipts
            WHERE CoursePaymentReceiptId = @CoursePaymentReceiptId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CoursePaymentReceiptId", SqlDbType.BigInt, coursePaymentReceiptId);

        return command.ExecuteNonQuery() > 0;
    }

    private static CoursePaymentReceipt MapCoursePaymentReceipt(SqlDataReader reader)
    {
        return new CoursePaymentReceipt
        {
            CoursePaymentReceiptId = reader.GetInt64(0),
            CoursePaymentId = reader.GetInt64(1),
            ImageData = reader.IsDBNull(2) ? null : (byte[])reader.GetValue(2),
            ImageContentType = reader.GetString(3),
            OriginalFileName = reader.GetString(4),
            Status = reader.GetString(5),
            SubmittedAt = reader.GetDateTime(6),
            ReviewedByPersonId = reader.IsDBNull(7) ? null : reader.GetInt64(7),
            ReviewerNameSnapshot = reader.IsDBNull(8) ? null : reader.GetString(8),
            ReviewedAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
            ReviewNotes = reader.IsDBNull(10) ? null : reader.GetString(10),
            ImageDeleteAfter = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
            ImageDeletedAt = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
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
