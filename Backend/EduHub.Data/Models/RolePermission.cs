using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.RolePermissions and provides ADO.NET operations for the table.
/// </summary>
public class RolePermission
{
    public long RoleId { get; set; }

    public long PermissionId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.RolePermissions ordered by primary key.
    /// </summary>
    public static async Task<List<RolePermission>> GetAllAsync(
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
    public static async Task<List<RolePermission>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<RolePermission>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT RoleId, PermissionId
            FROM dbo.RolePermissions
            ORDER BY RoleId, PermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<RolePermission> items = new List<RolePermission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapRolePermission(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<RolePermission?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId, long permissionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, roleId, permissionId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<RolePermission?> GetByIdAsync(
        DatabaseTransaction transaction,
        long roleId, long permissionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, roleId, permissionId, cancellationToken);
    }

    private static async Task<RolePermission?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long roleId, long permissionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT RoleId, PermissionId
            FROM dbo.RolePermissions
            WHERE RoleId = @RoleId AND PermissionId = @PermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapRolePermission(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.RolePermissions.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        RolePermission entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseTransaction transaction,
        RolePermission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        RolePermission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
            VALUES (@RoleId, @PermissionId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId, long permissionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, roleId, permissionId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long roleId, long permissionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, roleId, permissionId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long roleId, long permissionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.RolePermissions
            WHERE RoleId = @RoleId AND PermissionId = @PermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByRoleId query.
    /// </summary>
    public static async Task<List<RolePermission>> GetByRoleIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT RoleId, PermissionId
            FROM dbo.RolePermissions
            WHERE RoleId = @RoleId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<RolePermission> items = new List<RolePermission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapRolePermission(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns true when the user has an active Global role that grants the permission.
    /// </summary>
    public static async Task<bool> HasForActiveGlobalRoleAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        long permissionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.RolePermissions rp
                INNER JOIN dbo.Roles r ON r.RoleId = rp.RoleId
                INNER JOIN dbo.UserRoles ur ON ur.RoleId = r.RoleId
                WHERE ur.UserAccountId = @UserAccountId
                  AND rp.PermissionId = @PermissionId
                  AND r.Scope = N'Global'
                  AND r.IsActive = 1
            ) THEN 1 ELSE 0 END;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@UserAccountId", SqlDbType.BigInt).Value = userAccountId;
        command.Parameters.Add("@PermissionId", SqlDbType.BigInt).Value = permissionId;

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null && result != DBNull.Value && Convert.ToInt32(result) == 1;
    }

    private static RolePermission MapRolePermission(SqlDataReader reader)
    {
        return new RolePermission
        {
            RoleId = reader.GetInt64(0),
            PermissionId = reader.GetInt64(1),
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
