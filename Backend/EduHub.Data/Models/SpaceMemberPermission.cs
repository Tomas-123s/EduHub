using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.SpaceMemberPermissions and provides ADO.NET operations for the table.
/// </summary>
public class SpaceMemberPermission
{
    public long SpaceMemberPermissionId { get; set; }

    public long SpaceMemberId { get; set; }

    public long PermissionId { get; set; }

    public string Effect { get; set; } = string.Empty;

    public long AssignedByPersonId { get; set; }

    public DateTime AssignedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.SpaceMemberPermissions ordered by primary key.
    /// </summary>
    public static async Task<List<SpaceMemberPermission>> GetAllAsync(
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
    public static async Task<List<SpaceMemberPermission>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<SpaceMemberPermission>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberPermissionId, SpaceMemberId, PermissionId, Effect, AssignedByPersonId, AssignedAt, UpdatedAt
            FROM dbo.SpaceMemberPermissions
            ORDER BY SpaceMemberPermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<SpaceMemberPermission> items = new List<SpaceMemberPermission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceMemberPermission(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<SpaceMemberPermission?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberPermissionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, spaceMemberPermissionId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<SpaceMemberPermission?> GetByIdAsync(
        DatabaseTransaction transaction,
        long spaceMemberPermissionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, spaceMemberPermissionId, cancellationToken);
    }

    private static async Task<SpaceMemberPermission?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spaceMemberPermissionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberPermissionId, SpaceMemberId, PermissionId, Effect, AssignedByPersonId, AssignedAt, UpdatedAt
            FROM dbo.SpaceMemberPermissions
            WHERE SpaceMemberPermissionId = @SpaceMemberPermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceMemberPermissionId", SqlDbType.BigInt, spaceMemberPermissionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpaceMemberPermission(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.SpaceMemberPermissions and returns the generated SpaceMemberPermissionId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        SpaceMemberPermission entity, CancellationToken cancellationToken = default)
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
        SpaceMemberPermission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpaceMemberPermission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpaceMemberPermissions (SpaceMemberId, PermissionId, Effect, AssignedByPersonId)
            OUTPUT INSERTED.SpaceMemberPermissionId
            VALUES (@SpaceMemberId, @PermissionId, @Effect, @AssignedByPersonId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);
        AddParameter(command, "@Effect", SqlDbType.NVarChar, entity.Effect, size: 10);
        AddParameter(command, "@AssignedByPersonId", SqlDbType.BigInt, entity.AssignedByPersonId);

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
        SpaceMemberPermission entity, CancellationToken cancellationToken = default)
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
        SpaceMemberPermission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpaceMemberPermission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.SpaceMemberPermissions
            SET SpaceMemberId = @SpaceMemberId,
            PermissionId = @PermissionId,
            Effect = @Effect,
            AssignedByPersonId = @AssignedByPersonId,
            AssignedAt = @AssignedAt,
            UpdatedAt = SYSUTCDATETIME()
            WHERE SpaceMemberPermissionId = @SpaceMemberPermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);
        AddParameter(command, "@Effect", SqlDbType.NVarChar, entity.Effect, size: 10);
        AddParameter(command, "@AssignedByPersonId", SqlDbType.BigInt, entity.AssignedByPersonId);
        AddParameter(command, "@AssignedAt", SqlDbType.DateTime2, entity.AssignedAt);
        AddParameter(command, "@SpaceMemberPermissionId", SqlDbType.BigInt, entity.SpaceMemberPermissionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberPermissionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, spaceMemberPermissionId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long spaceMemberPermissionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, spaceMemberPermissionId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spaceMemberPermissionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.SpaceMemberPermissions
            WHERE SpaceMemberPermissionId = @SpaceMemberPermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceMemberPermissionId", SqlDbType.BigInt, spaceMemberPermissionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetBySpaceMemberId query.
    /// </summary>
    public static async Task<List<SpaceMemberPermission>> GetBySpaceMemberIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberPermissionId, SpaceMemberId, PermissionId, Effect, AssignedByPersonId, AssignedAt, UpdatedAt
            FROM dbo.SpaceMemberPermissions
            WHERE SpaceMemberId = @SpaceMemberId
            ORDER BY SpaceMemberPermissionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceMemberPermission> items = new List<SpaceMemberPermission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceMemberPermission(reader));
        }

        return items;
    }

    private static SpaceMemberPermission MapSpaceMemberPermission(SqlDataReader reader)
    {
        return new SpaceMemberPermission
        {
            SpaceMemberPermissionId = reader.GetInt64(0),
            SpaceMemberId = reader.GetInt64(1),
            PermissionId = reader.GetInt64(2),
            Effect = reader.GetString(3),
            AssignedByPersonId = reader.GetInt64(4),
            AssignedAt = reader.GetDateTime(5),
            UpdatedAt = reader.GetDateTime(6),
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
