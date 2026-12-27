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
    public static List<Role> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT RoleId, Name, Scope, Description, IsActive
            FROM dbo.Roles
            ORDER BY RoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Role> items = new List<Role>();
        while (reader.Read())
        {
            items.Add(MapRole(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static Role? GetById(DatabaseConnectionFactory connectionFactory, long roleId)
    {
        const string sql = @"
            SELECT RoleId, Name, Scope, Description, IsActive
            FROM dbo.Roles
            WHERE RoleId = @RoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapRole(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.Roles and returns the generated RoleId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, Role entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Roles (Name, Scope, Description, IsActive)
            OUTPUT INSERTED.RoleId
            VALUES (@Name, @Scope, @Description, @IsActive);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, Role entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Roles
            SET Name = @Name,
            Scope = @Scope,
            Description = @Description,
            IsActive = @IsActive
            WHERE RoleId = @RoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Scope", SqlDbType.NVarChar, entity.Scope, size: 20);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: 500);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long roleId)
    {
        const string sql = @"
            DELETE FROM dbo.Roles
            WHERE RoleId = @RoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, roleId);

        return command.ExecuteNonQuery() > 0;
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
