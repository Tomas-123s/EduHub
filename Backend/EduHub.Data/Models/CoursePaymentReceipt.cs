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
    public static async Task<List<CoursePaymentReceipt>> GetAllAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetAllCoreAsync(connection, null, cancellationToken);
    }

    /// <summary>
    /// Runs GetAll inside an existing database transaction.
    /// </summary>
    public static async Task<List<CoursePaymentReceipt>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CoursePaymentReceipt>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentReceiptId, CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.CoursePaymentReceipts
            ORDER BY CoursePaymentReceiptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CoursePaymentReceipt> items = new List<CoursePaymentReceipt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCoursePaymentReceipt(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CoursePaymentReceipt?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentReceiptId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, coursePaymentReceiptId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CoursePaymentReceipt?> GetByIdAsync(
        DatabaseTransaction transaction,
        long coursePaymentReceiptId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, coursePaymentReceiptId, cancellationToken);
    }

    private static async Task<CoursePaymentReceipt?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long coursePaymentReceiptId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentReceiptId, CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.CoursePaymentReceipts
            WHERE CoursePaymentReceiptId = @CoursePaymentReceiptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CoursePaymentReceiptId", SqlDbType.BigInt, coursePaymentReceiptId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCoursePaymentReceipt(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CoursePaymentReceipts and returns the generated CoursePaymentReceiptId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CoursePaymentReceipt entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        CoursePaymentReceipt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CoursePaymentReceipt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CoursePaymentReceipts (CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt)
            OUTPUT INSERTED.CoursePaymentReceiptId
            VALUES (@CoursePaymentId, @ImageData, @ImageContentType, @OriginalFileName, @Status, @ReviewedByPersonId, @ReviewerNameSnapshot, @ReviewedAt, @ReviewNotes, @ImageDeleteAfter, @ImageDeletedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        CoursePaymentReceipt entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Update inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseTransaction transaction,
        CoursePaymentReceipt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CoursePaymentReceipt entity, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentReceiptId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, coursePaymentReceiptId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long coursePaymentReceiptId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, coursePaymentReceiptId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long coursePaymentReceiptId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CoursePaymentReceipts
            WHERE CoursePaymentReceiptId = @CoursePaymentReceiptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CoursePaymentReceiptId", SqlDbType.BigInt, coursePaymentReceiptId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCoursePaymentId query.
    /// </summary>
    public static async Task<List<CoursePaymentReceipt>> GetByCoursePaymentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentReceiptId, CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.CoursePaymentReceipts
            WHERE CoursePaymentId = @CoursePaymentId
            ORDER BY SubmittedAt DESC, CoursePaymentReceiptId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CoursePaymentId", SqlDbType.BigInt, coursePaymentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CoursePaymentReceipt> items = new List<CoursePaymentReceipt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCoursePaymentReceipt(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetPendingByCoursePaymentId query.
    /// </summary>
    public static async Task<CoursePaymentReceipt?> GetPendingByCoursePaymentIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long coursePaymentId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentReceiptId, CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.CoursePaymentReceipts
            WHERE CoursePaymentId = @CoursePaymentId AND Status = N'Pending'
            ORDER BY CoursePaymentReceiptId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CoursePaymentId", SqlDbType.BigInt, coursePaymentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCoursePaymentReceipt(reader);
    }

    /// <summary>
    /// Returns receipts whose proof image retention deadline has passed.
    /// </summary>
    public static async Task<List<CoursePaymentReceipt>> GetDueForImageCleanupAsync(
        DatabaseConnectionFactory connectionFactory,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CoursePaymentReceiptId, CoursePaymentId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.CoursePaymentReceipts
            WHERE ImageData IS NOT NULL AND ImageDeletedAt IS NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeleteAfter <= @NowUtc
            ORDER BY CoursePaymentReceiptId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@NowUtc", SqlDbType.DateTime2, nowUtc);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CoursePaymentReceipt> items = new List<CoursePaymentReceipt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCoursePaymentReceipt(reader));
        }

        return items;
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
