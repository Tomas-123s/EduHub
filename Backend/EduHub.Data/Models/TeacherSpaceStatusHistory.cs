using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherSpaceStatusHistory and provides ADO.NET operations for the table.
/// </summary>
public class TeacherSpaceStatusHistory
{
    public long TeacherSpaceStatusHistoryId { get; set; }

    public long TeacherSpaceId { get; set; }

    public string OldStatus { get; set; } = string.Empty;

    public string NewStatus { get; set; } = string.Empty;

    public long? SpaceBlockingReasonId { get; set; }

    public long? ActorPersonId { get; set; }

    public string? ActorNameSnapshot { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Reason { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherSpaceStatusHistory ordered by primary key.
    /// </summary>
    public static async Task<List<TeacherSpaceStatusHistory>> GetAllAsync(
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
    public static async Task<List<TeacherSpaceStatusHistory>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherSpaceStatusHistory>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSpaceStatusHistoryId, TeacherSpaceId, OldStatus, NewStatus, SpaceBlockingReasonId, ActorPersonId, ActorNameSnapshot, ChangedAt, Reason
            FROM dbo.TeacherSpaceStatusHistory
            ORDER BY TeacherSpaceStatusHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherSpaceStatusHistory> items = new List<TeacherSpaceStatusHistory>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSpaceStatusHistory(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherSpaceStatusHistory?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceStatusHistoryId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, teacherSpaceStatusHistoryId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<TeacherSpaceStatusHistory?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceStatusHistoryId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, teacherSpaceStatusHistoryId, cancellationToken);
    }

    private static async Task<TeacherSpaceStatusHistory?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSpaceStatusHistoryId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSpaceStatusHistoryId, TeacherSpaceId, OldStatus, NewStatus, SpaceBlockingReasonId, ActorPersonId, ActorNameSnapshot, ChangedAt, Reason
            FROM dbo.TeacherSpaceStatusHistory
            WHERE TeacherSpaceStatusHistoryId = @TeacherSpaceStatusHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceStatusHistoryId", SqlDbType.BigInt, teacherSpaceStatusHistoryId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSpaceStatusHistory(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSpaceStatusHistory and returns the generated TeacherSpaceStatusHistoryId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherSpaceStatusHistory entity, CancellationToken cancellationToken = default)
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
        TeacherSpaceStatusHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSpaceStatusHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSpaceStatusHistory (TeacherSpaceId, OldStatus, NewStatus, SpaceBlockingReasonId, ActorPersonId, ActorNameSnapshot, Reason)
            OUTPUT INSERTED.TeacherSpaceStatusHistoryId
            VALUES (@TeacherSpaceId, @OldStatus, @NewStatus, @SpaceBlockingReasonId, @ActorPersonId, @ActorNameSnapshot, @Reason);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@OldStatus", SqlDbType.NVarChar, entity.OldStatus, size: 20);
        AddParameter(command, "@NewStatus", SqlDbType.NVarChar, entity.NewStatus, size: 20);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, entity.SpaceBlockingReasonId);
        AddParameter(command, "@ActorPersonId", SqlDbType.BigInt, entity.ActorPersonId);
        AddParameter(command, "@ActorNameSnapshot", SqlDbType.NVarChar, entity.ActorNameSnapshot, size: 200);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);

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
        TeacherSpaceStatusHistory entity, CancellationToken cancellationToken = default)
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
        TeacherSpaceStatusHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSpaceStatusHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherSpaceStatusHistory
            SET TeacherSpaceId = @TeacherSpaceId,
            OldStatus = @OldStatus,
            NewStatus = @NewStatus,
            SpaceBlockingReasonId = @SpaceBlockingReasonId,
            ActorPersonId = @ActorPersonId,
            ActorNameSnapshot = @ActorNameSnapshot,
            ChangedAt = @ChangedAt,
            Reason = @Reason
            WHERE TeacherSpaceStatusHistoryId = @TeacherSpaceStatusHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@OldStatus", SqlDbType.NVarChar, entity.OldStatus, size: 20);
        AddParameter(command, "@NewStatus", SqlDbType.NVarChar, entity.NewStatus, size: 20);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, entity.SpaceBlockingReasonId);
        AddParameter(command, "@ActorPersonId", SqlDbType.BigInt, entity.ActorPersonId);
        AddParameter(command, "@ActorNameSnapshot", SqlDbType.NVarChar, entity.ActorNameSnapshot, size: 200);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);
        AddParameter(command, "@TeacherSpaceStatusHistoryId", SqlDbType.BigInt, entity.TeacherSpaceStatusHistoryId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceStatusHistoryId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, teacherSpaceStatusHistoryId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long teacherSpaceStatusHistoryId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, teacherSpaceStatusHistoryId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSpaceStatusHistoryId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSpaceStatusHistory
            WHERE TeacherSpaceStatusHistoryId = @TeacherSpaceStatusHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceStatusHistoryId", SqlDbType.BigInt, teacherSpaceStatusHistoryId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<TeacherSpaceStatusHistory>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSpaceStatusHistoryId, TeacherSpaceId, OldStatus, NewStatus, SpaceBlockingReasonId, ActorPersonId, ActorNameSnapshot, ChangedAt, Reason
            FROM dbo.TeacherSpaceStatusHistory
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY ChangedAt DESC, TeacherSpaceStatusHistoryId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherSpaceStatusHistory> items = new List<TeacherSpaceStatusHistory>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSpaceStatusHistory(reader));
        }

        return items;
    }

    private static TeacherSpaceStatusHistory MapTeacherSpaceStatusHistory(SqlDataReader reader)
    {
        return new TeacherSpaceStatusHistory
        {
            TeacherSpaceStatusHistoryId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            OldStatus = reader.GetString(2),
            NewStatus = reader.GetString(3),
            SpaceBlockingReasonId = reader.IsDBNull(4) ? null : reader.GetInt64(4),
            ActorPersonId = reader.IsDBNull(5) ? null : reader.GetInt64(5),
            ActorNameSnapshot = reader.IsDBNull(6) ? null : reader.GetString(6),
            ChangedAt = reader.GetDateTime(7),
            Reason = reader.IsDBNull(8) ? null : reader.GetString(8),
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
