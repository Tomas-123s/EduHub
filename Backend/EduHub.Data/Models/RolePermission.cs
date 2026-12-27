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
    public static List<RolePermission> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT RoleId, PermissionId
            FROM dbo.RolePermissions
            ORDER BY RoleId, PermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<RolePermission> items = new List<RolePermission>();
        while (reader.Read())
        {
            items.Add(MapRolePermission(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static RolePermission? GetById(DatabaseConnectionFactory connectionFactory, long roleId, long permissionId)
    {
        const string sql = @"
            SELECT RoleId, PermissionId
            FROM dbo.RolePermissions
            WHERE RoleId = @RoleId AND PermissionId = @PermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapRolePermission(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.RolePermissions.
    /// </summary>
    public static bool Insert(DatabaseConnectionFactory connectionFactory, RolePermission entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.RolePermissions (RoleId, PermissionId)
            VALUES (@RoleId, @PermissionId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long roleId, long permissionId)
    {
        const string sql = @"
            DELETE FROM dbo.RolePermissions
            WHERE RoleId = @RoleId AND PermissionId = @PermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        return command.ExecuteNonQuery() > 0;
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
