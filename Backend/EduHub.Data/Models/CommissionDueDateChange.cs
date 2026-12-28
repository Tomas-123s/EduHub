using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CommissionDueDateChanges and provides ADO.NET operations for the table.
/// </summary>
public class CommissionDueDateChange
{
    public long CommissionDueDateChangeId { get; set; }

    public long MonthlyCommissionStatementId { get; set; }

    public string ChangeType { get; set; } = string.Empty;

    public DateTime PreviousDueAt { get; set; }

    public DateTime? NewDueAt { get; set; }

    public string Reason { get; set; } = string.Empty;

    public long ChangedByPersonId { get; set; }

    public string ChangedByNameSnapshot { get; set; } = string.Empty;

    public DateTime ChangedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CommissionDueDateChanges ordered by primary key.
    /// </summary>
    public static async Task<List<CommissionDueDateChange>> GetAllAsync(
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
    public static async Task<List<CommissionDueDateChange>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CommissionDueDateChange>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CommissionDueDateChangeId, MonthlyCommissionStatementId, ChangeType, PreviousDueAt, NewDueAt, Reason, ChangedByPersonId, ChangedByNameSnapshot, ChangedAt
            FROM dbo.CommissionDueDateChanges
            ORDER BY CommissionDueDateChangeId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CommissionDueDateChange> items = new List<CommissionDueDateChange>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCommissionDueDateChange(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CommissionDueDateChange?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long commissionDueDateChangeId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, commissionDueDateChangeId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CommissionDueDateChange?> GetByIdAsync(
        DatabaseTransaction transaction,
        long commissionDueDateChangeId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, commissionDueDateChangeId, cancellationToken);
    }

    private static async Task<CommissionDueDateChange?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long commissionDueDateChangeId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CommissionDueDateChangeId, MonthlyCommissionStatementId, ChangeType, PreviousDueAt, NewDueAt, Reason, ChangedByPersonId, ChangedByNameSnapshot, ChangedAt
            FROM dbo.CommissionDueDateChanges
            WHERE CommissionDueDateChangeId = @CommissionDueDateChangeId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CommissionDueDateChangeId", SqlDbType.BigInt, commissionDueDateChangeId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCommissionDueDateChange(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CommissionDueDateChanges and returns the generated CommissionDueDateChangeId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CommissionDueDateChange entity, CancellationToken cancellationToken = default)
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
        CommissionDueDateChange entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CommissionDueDateChange entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CommissionDueDateChanges (MonthlyCommissionStatementId, ChangeType, PreviousDueAt, NewDueAt, Reason, ChangedByPersonId, ChangedByNameSnapshot)
            OUTPUT INSERTED.CommissionDueDateChangeId
            VALUES (@MonthlyCommissionStatementId, @ChangeType, @PreviousDueAt, @NewDueAt, @Reason, @ChangedByPersonId, @ChangedByNameSnapshot);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@ChangeType", SqlDbType.NVarChar, entity.ChangeType, size: 20);
        AddParameter(command, "@PreviousDueAt", SqlDbType.DateTime2, entity.PreviousDueAt);
        AddParameter(command, "@NewDueAt", SqlDbType.DateTime2, entity.NewDueAt);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);
        AddParameter(command, "@ChangedByNameSnapshot", SqlDbType.NVarChar, entity.ChangedByNameSnapshot, size: 200);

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
        CommissionDueDateChange entity, CancellationToken cancellationToken = default)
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
        CommissionDueDateChange entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CommissionDueDateChange entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CommissionDueDateChanges
            SET MonthlyCommissionStatementId = @MonthlyCommissionStatementId,
            ChangeType = @ChangeType,
            PreviousDueAt = @PreviousDueAt,
            NewDueAt = @NewDueAt,
            Reason = @Reason,
            ChangedByPersonId = @ChangedByPersonId,
            ChangedByNameSnapshot = @ChangedByNameSnapshot,
            ChangedAt = @ChangedAt
            WHERE CommissionDueDateChangeId = @CommissionDueDateChangeId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@ChangeType", SqlDbType.NVarChar, entity.ChangeType, size: 20);
        AddParameter(command, "@PreviousDueAt", SqlDbType.DateTime2, entity.PreviousDueAt);
        AddParameter(command, "@NewDueAt", SqlDbType.DateTime2, entity.NewDueAt);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);
        AddParameter(command, "@ChangedByNameSnapshot", SqlDbType.NVarChar, entity.ChangedByNameSnapshot, size: 200);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@CommissionDueDateChangeId", SqlDbType.BigInt, entity.CommissionDueDateChangeId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long commissionDueDateChangeId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, commissionDueDateChangeId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long commissionDueDateChangeId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, commissionDueDateChangeId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long commissionDueDateChangeId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CommissionDueDateChanges
            WHERE CommissionDueDateChangeId = @CommissionDueDateChangeId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CommissionDueDateChangeId", SqlDbType.BigInt, commissionDueDateChangeId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    private static CommissionDueDateChange MapCommissionDueDateChange(SqlDataReader reader)
    {
        return new CommissionDueDateChange
        {
            CommissionDueDateChangeId = reader.GetInt64(0),
            MonthlyCommissionStatementId = reader.GetInt64(1),
            ChangeType = reader.GetString(2),
            PreviousDueAt = reader.GetDateTime(3),
            NewDueAt = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
            Reason = reader.GetString(5),
            ChangedByPersonId = reader.GetInt64(6),
            ChangedByNameSnapshot = reader.GetString(7),
            ChangedAt = reader.GetDateTime(8),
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
