using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Roles and provides ADO.NET operations for the table.
/// </summary>
public class Role
{
    public long RoleId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Scope { get; set; } = string.Empty;

    public string? Description { get; set; }

    public bool IsActive { get; set; } = true;

    /// <summary>
    /// Returns all rows from dbo.Roles ordered by primary key.
    /// </summary>
    public static async Task<List<Role>> GetAllAsync(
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
    public static async Task<List<Role>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Role>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT RoleId, Name, Scope, Description, IsActive
            FROM dbo.Roles
            ORDER BY RoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Role> items = new List<Role>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapRole(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns true when a user account has the named active role in the given scope.
    /// </summary>
    public static async Task<bool> IsAssignedToUserAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string scope,
        string roleName,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.UserRoles ur
                INNER JOIN dbo.Roles r ON r.RoleId = ur.RoleId
                WHERE ur.UserAccountId = @UserAccountId
                  AND r.Scope = @Scope
                  AND r.Name = @RoleName
                  AND r.IsActive = 1
            ) THEN 1 ELSE 0 END;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, userAccountId);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, scope, size: 20);
        AddParameter(command, "@RoleName", SqlDbType.NVarChar, roleName, size: 100);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null && result != DBNull.Value && Convert.ToInt32(result) == 1;
    }

    /// <summary>
    /// Returns the Global roles assigned to a user account.
    /// </summary>
    public static async Task<List<Role>> GetGlobalByUserAccountIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT r.RoleId, r.Name, r.Scope, r.Description, r.IsActive
            FROM dbo.Roles r
            INNER JOIN dbo.UserRoles ur ON ur.RoleId = r.RoleId
            WHERE ur.UserAccountId = @UserAccountId AND r.Scope = N'Global'
            ORDER BY r.RoleId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, userAccountId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Role> items = new List<Role>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapRole(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<Role?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, roleId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Role?> GetByIdAsync(
        DatabaseTransaction transaction,
        long roleId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, roleId, cancellationToken);
    }

    private static async Task<Role?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long roleId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT RoleId, Name, Scope, Description, IsActive
            FROM dbo.Roles
            WHERE RoleId = @RoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapRole(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.Roles and returns the generated RoleId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        Role entity, CancellationToken cancellationToken = default)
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
        Role entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Role entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Roles (Name, Scope, Description, IsActive)
            OUTPUT INSERTED.RoleId
            VALUES (@Name, @Scope, @Description, @IsActive);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);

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
        Role entity, CancellationToken cancellationToken = default)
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
        Role entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Role entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Roles
            SET Name = @Name,
            Scope = @Scope,
            Description = @Description,
            IsActive = @IsActive
            WHERE RoleId = @RoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, roleId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long roleId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, roleId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long roleId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Roles
            WHERE RoleId = @RoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByScopeAndName query.
    /// </summary>
    public static async Task<Role?> GetByScopeAndNameAsync(
        DatabaseConnectionFactory connectionFactory,
        string scope,
        string name,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT RoleId, Name, Scope, Description, IsActive
            FROM dbo.Roles
            WHERE Scope = @Scope AND Name = @Name;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, scope, size: 20);
        AddParameter(command, "@Name", SqlDbType.NVarChar, name, size: 100);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapRole(reader);
    }

    private static Role MapRole(SqlDataReader reader)
    {
        return new Role
        {
            RoleId = reader.GetInt64(0),
            Name = reader.GetString(1),
            Scope = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            IsActive = reader.GetBoolean(4),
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
