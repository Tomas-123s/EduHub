using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.MonthlyCommissionSettlements and provides ADO.NET operations for the table.
/// </summary>
public class MonthlyCommissionSettlement
{
    public long MonthlyCommissionSettlementId { get; set; }

    public long MonthlyCommissionStatementId { get; set; }

    public decimal AmountSnapshot { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.MonthlyCommissionSettlements ordered by primary key.
    /// </summary>
    public static async Task<List<MonthlyCommissionSettlement>> GetAllAsync(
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
    public static async Task<List<MonthlyCommissionSettlement>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<MonthlyCommissionSettlement>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementId, MonthlyCommissionStatementId, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.MonthlyCommissionSettlements
            ORDER BY MonthlyCommissionSettlementId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<MonthlyCommissionSettlement> items = new List<MonthlyCommissionSettlement>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapMonthlyCommissionSettlement(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<MonthlyCommissionSettlement?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionSettlementId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, monthlyCommissionSettlementId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<MonthlyCommissionSettlement?> GetByIdAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionSettlementId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, monthlyCommissionSettlementId, cancellationToken);
    }

    private static async Task<MonthlyCommissionSettlement?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCommissionSettlementId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementId, MonthlyCommissionStatementId, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.MonthlyCommissionSettlements
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionSettlement(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.MonthlyCommissionSettlements and returns the generated MonthlyCommissionSettlementId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        MonthlyCommissionSettlement entity, CancellationToken cancellationToken = default)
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
        MonthlyCommissionSettlement entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCommissionSettlement entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.MonthlyCommissionSettlements (MonthlyCommissionStatementId, AmountSnapshot, Status, ConfirmedAt)
            OUTPUT INSERTED.MonthlyCommissionSettlementId
            VALUES (@MonthlyCommissionStatementId, @AmountSnapshot, @Status, @ConfirmedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@AmountSnapshot", SqlDbType.Decimal, entity.AmountSnapshot, precision: 12, scale: 2);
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
        MonthlyCommissionSettlement entity, CancellationToken cancellationToken = default)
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
        MonthlyCommissionSettlement entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        MonthlyCommissionSettlement entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.MonthlyCommissionSettlements
            SET MonthlyCommissionStatementId = @MonthlyCommissionStatementId,
            AmountSnapshot = @AmountSnapshot,
            Status = @Status,
            ConfirmedAt = @ConfirmedAt
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@AmountSnapshot", SqlDbType.Decimal, entity.AmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, entity.MonthlyCommissionSettlementId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionSettlementId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, monthlyCommissionSettlementId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionSettlementId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, monthlyCommissionSettlementId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long monthlyCommissionSettlementId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.MonthlyCommissionSettlements
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByStatementId query.
    /// </summary>
    public static async Task<MonthlyCommissionSettlement?> GetByStatementIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long monthlyCommissionStatementId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementId, MonthlyCommissionStatementId, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.MonthlyCommissionSettlements
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId
            ORDER BY MonthlyCommissionSettlementId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionSettlement(reader);
    }

    /// <summary>
    /// Runs the GetByStatementId query.
    /// </summary>
    public static async Task<MonthlyCommissionSettlement?> GetByStatementIdAsync(
        DatabaseTransaction transaction,
        long monthlyCommissionStatementId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT MonthlyCommissionSettlementId, MonthlyCommissionStatementId, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.MonthlyCommissionSettlements
            WHERE MonthlyCommissionStatementId = @MonthlyCommissionStatementId
            ORDER BY MonthlyCommissionSettlementId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, monthlyCommissionStatementId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapMonthlyCommissionSettlement(reader);
    }

    private static MonthlyCommissionSettlement MapMonthlyCommissionSettlement(SqlDataReader reader)
    {
        return new MonthlyCommissionSettlement
        {
            MonthlyCommissionSettlementId = reader.GetInt64(0),
            MonthlyCommissionStatementId = reader.GetInt64(1),
            AmountSnapshot = reader.GetDecimal(2),
            Status = reader.GetString(3),
            CreatedAt = reader.GetDateTime(4),
            ConfirmedAt = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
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
