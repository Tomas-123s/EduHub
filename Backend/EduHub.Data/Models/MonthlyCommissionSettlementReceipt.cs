using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.MonthlyCommissionSettlementReceipts and provides ADO.NET operations for the table.
/// </summary>
public class MonthlyCommissionSettlementReceipt
{
    public long MonthlyCommissionSettlementReceiptId { get; set; }

    public long MonthlyCommissionSettlementId { get; set; }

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
    /// Returns all rows from dbo.MonthlyCommissionSettlementReceipts ordered by primary key.
    /// </summary>
    public static async Task<List<MonthlyCommissionSettlementReceipt>> GetAllAsync(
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
    public static async Task<List<MonthlyCommissionSettlementReceipt>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<MonthlyCommissionSettlementReceipt>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementReceiptId, MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.MonthlyCommissionSettlementReceipts
            ORDER BY MonthlyCommissionSettlementReceiptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<MonthlyCommissionSettlementReceipt> items = new List<MonthlyCommissionSettlementReceipt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCommissionSettlementReceipt(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<MonthlyCommissionSettlementReceipt?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionSettlementReceiptId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, monthlyCommissionSettlementReceiptId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<MonthlyCommissionSettlementReceipt?> GetByIdAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionSettlementReceiptId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, monthlyCommissionSettlementReceiptId, cancellationToken);
    }

    private static async Task<MonthlyCommissionSettlementReceipt?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCommissionSettlementReceiptId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementReceiptId, MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.MonthlyCommissionSettlementReceipts
            WHERE MonthlyCommissionSettlementReceiptId = @MonthlyCommissionSettlementReceiptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionSettlementReceiptId", SqlDbType.BigInt, monthlyCommissionSettlementReceiptId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionSettlementReceipt(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.MonthlyCommissionSettlementReceipts and returns the generated MonthlyCommissionSettlementReceiptId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        MonthlyCommissionSettlementReceipt entity, CancellationToken cancellationToken = default)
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
        MonthlyCommissionSettlementReceipt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCommissionSettlementReceipt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.MonthlyCommissionSettlementReceipts (MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt)
            OUTPUT INSERTED.MonthlyCommissionSettlementReceiptId
            VALUES (@MonthlyCommissionSettlementId, @ImageData, @ImageContentType, @OriginalFileName, @Status, @ReviewedByPersonId, @ReviewerNameSnapshot, @ReviewedAt, @ReviewNotes, @ImageDeleteAfter, @ImageDeletedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, entity.MonthlyCommissionSettlementId);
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
        MonthlyCommissionSettlementReceipt entity, CancellationToken cancellationToken = default)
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
        MonthlyCommissionSettlementReceipt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCommissionSettlementReceipt entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.MonthlyCommissionSettlementReceipts
            SET MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId,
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
            WHERE MonthlyCommissionSettlementReceiptId = @MonthlyCommissionSettlementReceiptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, entity.MonthlyCommissionSettlementId);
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
        AddParameter(command, "@MonthlyCommissionSettlementReceiptId", SqlDbType.BigInt, entity.MonthlyCommissionSettlementReceiptId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionSettlementReceiptId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, monthlyCommissionSettlementReceiptId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionSettlementReceiptId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, monthlyCommissionSettlementReceiptId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCommissionSettlementReceiptId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.MonthlyCommissionSettlementReceipts
            WHERE MonthlyCommissionSettlementReceiptId = @MonthlyCommissionSettlementReceiptId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionSettlementReceiptId", SqlDbType.BigInt, monthlyCommissionSettlementReceiptId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetBySettlementId query.
    /// </summary>
    public static async Task<List<MonthlyCommissionSettlementReceipt>> GetBySettlementIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionSettlementId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementReceiptId, MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.MonthlyCommissionSettlementReceipts
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId
            ORDER BY SubmittedAt DESC, MonthlyCommissionSettlementReceiptId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<MonthlyCommissionSettlementReceipt> items = new List<MonthlyCommissionSettlementReceipt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCommissionSettlementReceipt(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetBySettlementId query.
    /// </summary>
    public static async Task<List<MonthlyCommissionSettlementReceipt>> GetBySettlementIdAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionSettlementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT MonthlyCommissionSettlementReceiptId, MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.MonthlyCommissionSettlementReceipts
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId
            ORDER BY SubmittedAt DESC, MonthlyCommissionSettlementReceiptId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<MonthlyCommissionSettlementReceipt> items = new List<MonthlyCommissionSettlementReceipt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCommissionSettlementReceipt(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetPendingBySettlementId query.
    /// </summary>
    public static async Task<MonthlyCommissionSettlementReceipt?> GetPendingBySettlementIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionSettlementId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementReceiptId, MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.MonthlyCommissionSettlementReceipts
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId AND Status = N'Pending'
            ORDER BY MonthlyCommissionSettlementReceiptId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionSettlementReceipt(reader);
    }

    /// <summary>
    /// Runs the GetPendingBySettlementId query.
    /// </summary>
    public static async Task<MonthlyCommissionSettlementReceipt?> GetPendingBySettlementIdAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionSettlementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT MonthlyCommissionSettlementReceiptId, MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.MonthlyCommissionSettlementReceipts
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId AND Status = N'Pending'
            ORDER BY MonthlyCommissionSettlementReceiptId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionSettlementReceipt(reader);
    }

    /// <summary>
    /// Returns settlement receipts whose image retention deadline has passed.
    /// </summary>
    public static async Task<List<MonthlyCommissionSettlementReceipt>> GetDueForImageCleanupAsync(
        DatabaseConnectionFactory connectionFactory,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementReceiptId, MonthlyCommissionSettlementId, ImageData, ImageContentType, OriginalFileName, Status, SubmittedAt, ReviewedByPersonId, ReviewerNameSnapshot, ReviewedAt, ReviewNotes, ImageDeleteAfter, ImageDeletedAt
            FROM dbo.MonthlyCommissionSettlementReceipts
            WHERE ImageData IS NOT NULL AND ImageDeletedAt IS NULL AND ImageDeleteAfter IS NOT NULL AND ImageDeleteAfter <= @NowUtc
            ORDER BY MonthlyCommissionSettlementReceiptId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@NowUtc", SqlDbType.DateTime2, nowUtc);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<MonthlyCommissionSettlementReceipt> items = new List<MonthlyCommissionSettlementReceipt>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCommissionSettlementReceipt(reader));
        }

        return items;
    }

    private static MonthlyCommissionSettlementReceipt MapMonthlyCommissionSettlementReceipt(SqlDataReader reader)
    {
        return new MonthlyCommissionSettlementReceipt
        {
            MonthlyCommissionSettlementReceiptId = reader.GetInt64(0),
            MonthlyCommissionSettlementId = reader.GetInt64(1),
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
