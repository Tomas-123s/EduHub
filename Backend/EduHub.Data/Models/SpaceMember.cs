using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.SpaceMembers and provides ADO.NET operations for the table.
/// </summary>
public class SpaceMember
{
    public long SpaceMemberId { get; set; }

    public long TeacherSpaceId { get; set; }

    public long PersonId { get; set; }

    public long RoleId { get; set; }

    public string Status { get; set; } = "Active";

    public DateTime JoinedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.SpaceMembers ordered by primary key.
    /// </summary>
    public static List<SpaceMember> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt
            FROM dbo.SpaceMembers
            ORDER BY SpaceMemberId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<SpaceMember> items = new List<SpaceMember>();
        while (reader.Read())
        {
            items.Add(MapSpaceMember(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static SpaceMember? GetById(DatabaseConnectionFactory connectionFactory, long spaceMemberId)
    {
        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt
            FROM dbo.SpaceMembers
            WHERE SpaceMemberId = @SpaceMemberId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapSpaceMember(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.SpaceMembers and returns the generated SpaceMemberId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, SpaceMember entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpaceMembers (TeacherSpaceId, PersonId, RoleId, Status, EndedAt)
            OUTPUT INSERTED.SpaceMemberId
            VALUES (@TeacherSpaceId, @PersonId, @RoleId, @Status, @EndedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, SpaceMember entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.SpaceMembers
            SET TeacherSpaceId = @TeacherSpaceId,
            PersonId = @PersonId,
            RoleId = @RoleId,
            Status = @Status,
            JoinedAt = @JoinedAt,
            EndedAt = @EndedAt
            WHERE SpaceMemberId = @SpaceMemberId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@JoinedAt", SqlDbType.DateTime2, entity.JoinedAt);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long spaceMemberId)
    {
        const string sql = @"
            DELETE FROM dbo.SpaceMembers
            WHERE SpaceMemberId = @SpaceMemberId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        return command.ExecuteNonQuery() > 0;
    }

    private static SpaceMember MapSpaceMember(SqlDataReader reader)
    {
        return new SpaceMember
        {
            SpaceMemberId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            PersonId = reader.GetInt64(2),
            RoleId = reader.GetInt64(3),
            Status = reader.GetString(4),
            JoinedAt = reader.GetDateTime(5),
            EndedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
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
