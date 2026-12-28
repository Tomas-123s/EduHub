using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Permissions and provides ADO.NET operations for the table.
/// </summary>
public class Permission
{
    public long PermissionId { get; set; }

    public string PermissionKey { get; set; } = string.Empty;

    public string Scope { get; set; } = string.Empty;

    public string? Description { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Permissions ordered by primary key.
    /// </summary>
    public static async Task<List<Permission>> GetAllAsync(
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
    public static async Task<List<Permission>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Permission>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PermissionId, PermissionKey, Scope, Description
            FROM dbo.Permissions
            ORDER BY PermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Permission> items = new List<Permission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapPermission(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns all permissions assigned to a role.
    /// </summary>
    public static async Task<List<Permission>> GetByRoleIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT p.PermissionId, p.PermissionKey, p.Scope, p.Description
            FROM dbo.Permissions p
            INNER JOIN dbo.RolePermissions rp ON rp.PermissionId = p.PermissionId
            WHERE rp.RoleId = @RoleId
            ORDER BY p.PermissionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Permission> items = new List<Permission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapPermission(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<Permission?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long permissionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, permissionId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Permission?> GetByIdAsync(
        DatabaseTransaction transaction,
        long permissionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, permissionId, cancellationToken);
    }

    private static async Task<Permission?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long permissionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PermissionId, PermissionKey, Scope, Description
            FROM dbo.Permissions
            WHERE PermissionId = @PermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapPermission(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.Permissions and returns the generated PermissionId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        Permission entity, CancellationToken cancellationToken = default)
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
        Permission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Permission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Permissions (PermissionKey, Scope, Description)
            OUTPUT INSERTED.PermissionId
            VALUES (@PermissionKey, @Scope, @Description);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PermissionKey", SqlDbType.NVarChar, entity.PermissionKey, size: 150);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);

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
        Permission entity, CancellationToken cancellationToken = default)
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
        Permission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Permission entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Permissions
            SET PermissionKey = @PermissionKey,
            Scope = @Scope,
            Description = @Description
            WHERE PermissionId = @PermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PermissionKey", SqlDbType.NVarChar, entity.PermissionKey, size: 150);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long permissionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, permissionId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long permissionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, permissionId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long permissionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Permissions
            WHERE PermissionId = @PermissionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByPermissionKey query.
    /// </summary>
    public static async Task<Permission?> GetByPermissionKeyAsync(
        DatabaseConnectionFactory connectionFactory,
        string permissionKey,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PermissionId, PermissionKey, Scope, Description
            FROM dbo.Permissions
            WHERE PermissionKey = @PermissionKey;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PermissionKey", SqlDbType.NVarChar, permissionKey, size: 150);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapPermission(reader);
    }

    /// <summary>
    /// Returns all permissions for one scope ordered by PermissionId.
    /// </summary>
    public static async Task<List<Permission>> GetByScopeAsync(
        DatabaseConnectionFactory connectionFactory,
        string scope,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PermissionId, PermissionKey, Scope, Description
            FROM dbo.Permissions
            WHERE Scope = @Scope
            ORDER BY PermissionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, scope, size: 20);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Permission> items = new List<Permission>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapPermission(reader));
        }

        return items;
    }

    private static Permission MapPermission(SqlDataReader reader)
    {
        return new Permission
        {
            PermissionId = reader.GetInt64(0),
            PermissionKey = reader.GetString(1),
            Scope = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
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
