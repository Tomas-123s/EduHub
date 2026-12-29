using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherSubscriptionPayments and provides ADO.NET operations for the table.
/// </summary>
public class TeacherSubscriptionPayment
{
    public long TeacherSubscriptionPaymentId { get; set; }

    public long? TeacherSubscriptionId { get; set; }

    public long SubscriptionIdSnapshot { get; set; }

    public long TeacherSpaceIdSnapshot { get; set; }

    public long TeacherPersonIdSnapshot { get; set; }

    public string TeacherNameSnapshot { get; set; } = string.Empty;

    public string TeacherPhoneSnapshot { get; set; } = string.Empty;

    public string PlanNameSnapshot { get; set; } = string.Empty;

    public decimal AmountSnapshot { get; set; }

    public long? AppliedDiscountId { get; set; }

    public decimal? OriginalAmountSnapshot { get; set; }

    public string? DiscountTypeSnapshot { get; set; }

    public decimal? DiscountValueSnapshot { get; set; }

    public decimal DiscountAmountSnapshot { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherSubscriptionPayments ordered by primary key.
    /// </summary>
    public static async Task<List<TeacherSubscriptionPayment>> GetAllAsync(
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
    public static async Task<List<TeacherSubscriptionPayment>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherSubscriptionPayment>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, AppliedDiscountId, OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            ORDER BY TeacherSubscriptionPaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherSubscriptionPayment> items = new List<TeacherSubscriptionPayment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSubscriptionPayment(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherSubscriptionPayment?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionPaymentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, teacherSubscriptionPaymentId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<TeacherSubscriptionPayment?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherSubscriptionPaymentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, teacherSubscriptionPaymentId, cancellationToken);
    }

    private static async Task<TeacherSubscriptionPayment?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSubscriptionPaymentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, AppliedDiscountId, OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionPaymentId = @TeacherSubscriptionPaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSubscriptionPaymentId", SqlDbType.BigInt, teacherSubscriptionPaymentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscriptionPayment(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSubscriptionPayments and returns the generated TeacherSubscriptionPaymentId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherSubscriptionPayment entity, CancellationToken cancellationToken = default)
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
        TeacherSubscriptionPayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSubscriptionPayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSubscriptionPayments (TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, AppliedDiscountId, OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, Status, ConfirmedAt)
            OUTPUT INSERTED.TeacherSubscriptionPaymentId
            VALUES (@TeacherSubscriptionId, @SubscriptionIdSnapshot, @TeacherSpaceIdSnapshot, @TeacherPersonIdSnapshot, @TeacherNameSnapshot, @TeacherPhoneSnapshot, @PlanNameSnapshot, @AmountSnapshot, @AppliedDiscountId, @OriginalAmountSnapshot, @DiscountTypeSnapshot, @DiscountValueSnapshot, @DiscountAmountSnapshot, @Status, @ConfirmedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);
        AddParameter(command, "@SubscriptionIdSnapshot", SqlDbType.BigInt, entity.SubscriptionIdSnapshot);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@PlanNameSnapshot", SqlDbType.NVarChar, entity.PlanNameSnapshot, size: 100);
        AddParameter(command, "@AmountSnapshot", SqlDbType.Decimal, entity.AmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@AppliedDiscountId", SqlDbType.BigInt, entity.AppliedDiscountId);
        AddParameter(command, "@OriginalAmountSnapshot", SqlDbType.Decimal, entity.OriginalAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@DiscountTypeSnapshot", SqlDbType.NVarChar, entity.DiscountTypeSnapshot, size: 20);
        AddParameter(command, "@DiscountValueSnapshot", SqlDbType.Decimal, entity.DiscountValueSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@DiscountAmountSnapshot", SqlDbType.Decimal, entity.DiscountAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);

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
        TeacherSubscriptionPayment entity, CancellationToken cancellationToken = default)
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
        TeacherSubscriptionPayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSubscriptionPayment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherSubscriptionPayments
            SET TeacherSubscriptionId = @TeacherSubscriptionId,
            SubscriptionIdSnapshot = @SubscriptionIdSnapshot,
            TeacherSpaceIdSnapshot = @TeacherSpaceIdSnapshot,
            TeacherPersonIdSnapshot = @TeacherPersonIdSnapshot,
            TeacherNameSnapshot = @TeacherNameSnapshot,
            TeacherPhoneSnapshot = @TeacherPhoneSnapshot,
            PlanNameSnapshot = @PlanNameSnapshot,
            AmountSnapshot = @AmountSnapshot,
            AppliedDiscountId = @AppliedDiscountId,
            OriginalAmountSnapshot = @OriginalAmountSnapshot,
            DiscountTypeSnapshot = @DiscountTypeSnapshot,
            DiscountValueSnapshot = @DiscountValueSnapshot,
            DiscountAmountSnapshot = @DiscountAmountSnapshot,
            Status = @Status,
            ConfirmedAt = @ConfirmedAt
            WHERE TeacherSubscriptionPaymentId = @TeacherSubscriptionPaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);
        AddParameter(command, "@SubscriptionIdSnapshot", SqlDbType.BigInt, entity.SubscriptionIdSnapshot);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@PlanNameSnapshot", SqlDbType.NVarChar, entity.PlanNameSnapshot, size: 100);
        AddParameter(command, "@AmountSnapshot", SqlDbType.Decimal, entity.AmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@AppliedDiscountId", SqlDbType.BigInt, entity.AppliedDiscountId);
        AddParameter(command, "@OriginalAmountSnapshot", SqlDbType.Decimal, entity.OriginalAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@DiscountTypeSnapshot", SqlDbType.NVarChar, entity.DiscountTypeSnapshot, size: 20);
        AddParameter(command, "@DiscountValueSnapshot", SqlDbType.Decimal, entity.DiscountValueSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@DiscountAmountSnapshot", SqlDbType.Decimal, entity.DiscountAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);
        AddParameter(command, "@TeacherSubscriptionPaymentId", SqlDbType.BigInt, entity.TeacherSubscriptionPaymentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionPaymentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, teacherSubscriptionPaymentId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long teacherSubscriptionPaymentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, teacherSubscriptionPaymentId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSubscriptionPaymentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionPaymentId = @TeacherSubscriptionPaymentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSubscriptionPaymentId", SqlDbType.BigInt, teacherSubscriptionPaymentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSubscriptionId query.
    /// </summary>
    public static async Task<List<TeacherSubscriptionPayment>> GetByTeacherSubscriptionIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, AppliedDiscountId, OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId
            ORDER BY TeacherSubscriptionPaymentId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherSubscriptionPayment> items = new List<TeacherSubscriptionPayment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSubscriptionPayment(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSubscriptionId query.
    /// </summary>
    public static async Task<List<TeacherSubscriptionPayment>> GetByTeacherSubscriptionIdAsync(
        DatabaseTransaction transaction,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, AppliedDiscountId, OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId
            ORDER BY TeacherSubscriptionPaymentId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherSubscriptionPayment> items = new List<TeacherSubscriptionPayment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSubscriptionPayment(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetNonCancelledByTeacherSubscriptionId query.
    /// </summary>
    public static async Task<TeacherSubscriptionPayment?> GetNonCancelledByTeacherSubscriptionIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, AppliedDiscountId, OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId AND Status <> N'Cancelled'
            ORDER BY TeacherSubscriptionPaymentId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscriptionPayment(reader);
    }

    /// <summary>
    /// Runs the GetNonCancelledByTeacherSubscriptionId query.
    /// </summary>
    public static async Task<TeacherSubscriptionPayment?> GetNonCancelledByTeacherSubscriptionIdAsync(
        DatabaseTransaction transaction,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, AppliedDiscountId, OriginalAmountSnapshot, DiscountTypeSnapshot, DiscountValueSnapshot, DiscountAmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId AND Status <> N'Cancelled'
            ORDER BY TeacherSubscriptionPaymentId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscriptionPayment(reader);
    }

    private static TeacherSubscriptionPayment MapTeacherSubscriptionPayment(SqlDataReader reader)
    {
        return new TeacherSubscriptionPayment
        {
            TeacherSubscriptionPaymentId = reader.GetInt64(0),
            TeacherSubscriptionId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            SubscriptionIdSnapshot = reader.GetInt64(2),
            TeacherSpaceIdSnapshot = reader.GetInt64(3),
            TeacherPersonIdSnapshot = reader.GetInt64(4),
            TeacherNameSnapshot = reader.GetString(5),
            TeacherPhoneSnapshot = reader.GetString(6),
            PlanNameSnapshot = reader.GetString(7),
            AmountSnapshot = reader.GetDecimal(8),
            AppliedDiscountId = reader.IsDBNull(9) ? null : reader.GetInt64(9),
            OriginalAmountSnapshot = reader.IsDBNull(10) ? null : reader.GetDecimal(10),
            DiscountTypeSnapshot = reader.IsDBNull(11) ? null : reader.GetString(11),
            DiscountValueSnapshot = reader.IsDBNull(12) ? null : reader.GetDecimal(12),
            DiscountAmountSnapshot = reader.GetDecimal(13),
            Status = reader.GetString(14),
            CreatedAt = reader.GetDateTime(15),
            ConfirmedAt = reader.IsDBNull(16) ? null : reader.GetDateTime(16),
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
