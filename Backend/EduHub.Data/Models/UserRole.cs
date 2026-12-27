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
    public static List<UserRole> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT UserRoleId, UserAccountId, RoleId, AssignedAt, AssignedByPersonId
            FROM dbo.UserRoles
            ORDER BY UserRoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<UserRole> items = new List<UserRole>();
        while (reader.Read())
        {
            items.Add(MapUserRole(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static UserRole? GetById(DatabaseConnectionFactory connectionFactory, long userRoleId)
    {
        const string sql = @"
            SELECT UserRoleId, UserAccountId, RoleId, AssignedAt, AssignedByPersonId
            FROM dbo.UserRoles
            WHERE UserRoleId = @UserRoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserRoleId", SqlDbType.BigInt, userRoleId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapUserRole(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.UserRoles and returns the generated UserRoleId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, UserRole entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.UserRoles (UserAccountId, RoleId, AssignedByPersonId)
            OUTPUT INSERTED.UserRoleId
            VALUES (@UserAccountId, @RoleId, @AssignedByPersonId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, entity.UserAccountId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@AssignedByPersonId", SqlDbType.BigInt, entity.AssignedByPersonId);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, UserRole entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.UserRoles
            SET UserAccountId = @UserAccountId,
            RoleId = @RoleId,
            AssignedAt = @AssignedAt,
            AssignedByPersonId = @AssignedByPersonId
            WHERE UserRoleId = @UserRoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserAccountId", SqlDbType.BigInt, entity.UserAccountId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@AssignedAt", SqlDbType.DateTime2, entity.AssignedAt);
        AddParameter(command, "@AssignedByPersonId", SqlDbType.BigInt, entity.AssignedByPersonId);
        AddParameter(command, "@UserRoleId", SqlDbType.BigInt, entity.UserRoleId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long userRoleId)
    {
        const string sql = @"
            DELETE FROM dbo.UserRoles
            WHERE UserRoleId = @UserRoleId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@UserRoleId", SqlDbType.BigInt, userRoleId);

        return command.ExecuteNonQuery() > 0;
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
