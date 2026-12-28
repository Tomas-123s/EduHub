using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.UserRoles and provides ADO.NET operations for the table.
/// </summary>
public class UserRole
{
    public long UserRoleId { get; set; }

    public long UserAccountId { get; set; }

    public long RoleId { get; set; }

    public DateTime AssignedAt { get; set; }

    public long? AssignedByPersonId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.UserRoles ordered by primary key.
    /// </summary>
    public static async Task<List<UserRole>> GetAllAsync(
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
    public static async Task<List<UserRole>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<UserRole>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT UserRoleId, UserAccountId, RoleId, AssignedAt, AssignedByPersonId
            FROM dbo.UserRoles
            ORDER BY UserRoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<UserRole> items = new List<UserRole>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapUserRole(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<UserRole?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long userRoleId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, userRoleId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<UserRole?> GetByIdAsync(
        DatabaseTransaction transaction,
        long userRoleId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, userRoleId, cancellationToken);
    }

    private static async Task<UserRole?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long userRoleId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT UserRoleId, UserAccountId, RoleId, AssignedAt, AssignedByPersonId
            FROM dbo.UserRoles
            WHERE UserRoleId = @UserRoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@UserRoleId", SqlDbType.BigInt, userRoleId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapUserRole(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.UserRoles and returns the generated UserRoleId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        UserRole entity, CancellationToken cancellationToken = default)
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
        UserRole entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        UserRole entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.UserRoles (UserAccountId, RoleId, AssignedByPersonId)
            OUTPUT INSERTED.UserRoleId
            VALUES (@UserAccountId, @RoleId, @AssignedByPersonId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, entity.UserAccountId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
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
        UserRole entity, CancellationToken cancellationToken = default)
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
        UserRole entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        UserRole entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.UserRoles
            SET UserAccountId = @UserAccountId,
            RoleId = @RoleId,
            AssignedAt = @AssignedAt,
            AssignedByPersonId = @AssignedByPersonId
            WHERE UserRoleId = @UserRoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, entity.UserAccountId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@AssignedAt", SqlDbType.DateTime2, entity.AssignedAt);
        AddParameter(command, "@AssignedByPersonId", SqlDbType.BigInt, entity.AssignedByPersonId);
        AddParameter(command, "@UserRoleId", SqlDbType.BigInt, entity.UserRoleId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long userRoleId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, userRoleId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long userRoleId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, userRoleId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long userRoleId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.UserRoles
            WHERE UserRoleId = @UserRoleId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@UserRoleId", SqlDbType.BigInt, userRoleId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByUserAccountId query.
    /// </summary>
    public static async Task<List<UserRole>> GetByUserAccountIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT UserRoleId, UserAccountId, RoleId, AssignedAt, AssignedByPersonId
            FROM dbo.UserRoles
            WHERE UserAccountId = @UserAccountId
            ORDER BY UserRoleId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, userAccountId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<UserRole> items = new List<UserRole>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapUserRole(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByRoleId query.
    /// </summary>
    public static async Task<List<UserRole>> GetByRoleIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT UserRoleId, UserAccountId, RoleId, AssignedAt, AssignedByPersonId
            FROM dbo.UserRoles
            WHERE RoleId = @RoleId
            ORDER BY UserRoleId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<UserRole> items = new List<UserRole>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapUserRole(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the Exists query.
    /// </summary>
    public static async Task<bool> ExistsAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        long roleId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.UserRoles
                WHERE UserAccountId = @UserAccountId AND RoleId = @RoleId
            ) THEN 1 ELSE 0 END;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, userAccountId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null && result != DBNull.Value && Convert.ToInt32(result) == 1;
    }

    private static UserRole MapUserRole(SqlDataReader reader)
    {
        return new UserRole
        {
            UserRoleId = reader.GetInt64(0),
            UserAccountId = reader.GetInt64(1),
            RoleId = reader.GetInt64(2),
            AssignedAt = reader.GetDateTime(3),
            AssignedByPersonId = reader.IsDBNull(4) ? null : reader.GetInt64(4),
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
