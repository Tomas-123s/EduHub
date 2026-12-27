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
    public static List<Permission> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT PermissionId, PermissionKey, Scope, Description
            FROM dbo.Permissions
            ORDER BY PermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Permission> items = new List<Permission>();
        while (reader.Read())
        {
            items.Add(MapPermission(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static Permission? GetById(DatabaseConnectionFactory connectionFactory, long permissionId)
    {
        const string sql = @"
            SELECT PermissionId, PermissionKey, Scope, Description
            FROM dbo.Permissions
            WHERE PermissionId = @PermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapPermission(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.Permissions and returns the generated PermissionId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, Permission entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Permissions (PermissionKey, Scope, Description)
            OUTPUT INSERTED.PermissionId
            VALUES (@PermissionKey, @Scope, @Description);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PermissionKey", SqlDbType.NVarChar, entity.PermissionKey, size: 150);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);

        object? result = command.ExecuteScalar();
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, Permission entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Permissions
            SET PermissionKey = @PermissionKey,
            Scope = @Scope,
            Description = @Description
            WHERE PermissionId = @PermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PermissionKey", SqlDbType.NVarChar, entity.PermissionKey, size: 150);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long permissionId)
    {
        const string sql = @"
            DELETE FROM dbo.Permissions
            WHERE PermissionId = @PermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, permissionId);

        return command.ExecuteNonQuery() > 0;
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
