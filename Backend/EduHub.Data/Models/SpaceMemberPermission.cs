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
    public static List<SpaceMemberPermission> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT SpaceMemberPermissionId, SpaceMemberId, PermissionId, Effect, AssignedByPersonId, AssignedAt, UpdatedAt
            FROM dbo.SpaceMemberPermissions
            ORDER BY SpaceMemberPermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<SpaceMemberPermission> items = new List<SpaceMemberPermission>();
        while (reader.Read())
        {
            items.Add(MapSpaceMemberPermission(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static SpaceMemberPermission? GetById(DatabaseConnectionFactory connectionFactory, long spaceMemberPermissionId)
    {
        const string sql = @"
            SELECT SpaceMemberPermissionId, SpaceMemberId, PermissionId, Effect, AssignedByPersonId, AssignedAt, UpdatedAt
            FROM dbo.SpaceMemberPermissions
            WHERE SpaceMemberPermissionId = @SpaceMemberPermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberPermissionId", SqlDbType.BigInt, spaceMemberPermissionId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapSpaceMemberPermission(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.SpaceMemberPermissions and returns the generated SpaceMemberPermissionId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, SpaceMemberPermission entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpaceMemberPermissions (SpaceMemberId, PermissionId, Effect, AssignedByPersonId)
            OUTPUT INSERTED.SpaceMemberPermissionId
            VALUES (@SpaceMemberId, @PermissionId, @Effect, @AssignedByPersonId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);
        AddParameter(command, "@Effect", SqlDbType.NVarChar, entity.Effect, size: 10);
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
    public static bool Update(DatabaseConnectionFactory connectionFactory, SpaceMemberPermission entity)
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

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@PermissionId", SqlDbType.BigInt, entity.PermissionId);
        AddParameter(command, "@Effect", SqlDbType.NVarChar, entity.Effect, size: 10);
        AddParameter(command, "@AssignedByPersonId", SqlDbType.BigInt, entity.AssignedByPersonId);
        AddParameter(command, "@AssignedAt", SqlDbType.DateTime2, entity.AssignedAt);
        AddParameter(command, "@SpaceMemberPermissionId", SqlDbType.BigInt, entity.SpaceMemberPermissionId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long spaceMemberPermissionId)
    {
        const string sql = @"
            DELETE FROM dbo.SpaceMemberPermissions
            WHERE SpaceMemberPermissionId = @SpaceMemberPermissionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberPermissionId", SqlDbType.BigInt, spaceMemberPermissionId);

        return command.ExecuteNonQuery() > 0;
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
