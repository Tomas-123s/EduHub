using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherSpaceStatusHistory and provides ADO.NET operations for the table.
/// </summary>
public class TeacherSpaceStatusHistory
{
    public long TeacherSpaceStatusHistoryId { get; set; }

    public long TeacherSpaceId { get; set; }

    public string OldStatus { get; set; } = string.Empty;

    public string NewStatus { get; set; } = string.Empty;

    public long? SpaceBlockingReasonId { get; set; }

    public long? ActorPersonId { get; set; }

    public string? ActorNameSnapshot { get; set; }

    public DateTime ChangedAt { get; set; }

    public string? Reason { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherSpaceStatusHistory ordered by primary key.
    /// </summary>
    public static List<TeacherSpaceStatusHistory> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT TeacherSpaceStatusHistoryId, TeacherSpaceId, OldStatus, NewStatus, SpaceBlockingReasonId, ActorPersonId, ActorNameSnapshot, ChangedAt, Reason
            FROM dbo.TeacherSpaceStatusHistory
            ORDER BY TeacherSpaceStatusHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherSpaceStatusHistory> items = new List<TeacherSpaceStatusHistory>();
        while (reader.Read())
        {
            items.Add(MapTeacherSpaceStatusHistory(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherSpaceStatusHistory? GetById(DatabaseConnectionFactory connectionFactory, long teacherSpaceStatusHistoryId)
    {
        const string sql = @"
            SELECT TeacherSpaceStatusHistoryId, TeacherSpaceId, OldStatus, NewStatus, SpaceBlockingReasonId, ActorPersonId, ActorNameSnapshot, ChangedAt, Reason
            FROM dbo.TeacherSpaceStatusHistory
            WHERE TeacherSpaceStatusHistoryId = @TeacherSpaceStatusHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceStatusHistoryId", SqlDbType.BigInt, teacherSpaceStatusHistoryId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherSpaceStatusHistory(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSpaceStatusHistory and returns the generated TeacherSpaceStatusHistoryId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, TeacherSpaceStatusHistory entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSpaceStatusHistory (TeacherSpaceId, OldStatus, NewStatus, SpaceBlockingReasonId, ActorPersonId, ActorNameSnapshot, Reason)
            OUTPUT INSERTED.TeacherSpaceStatusHistoryId
            VALUES (@TeacherSpaceId, @OldStatus, @NewStatus, @SpaceBlockingReasonId, @ActorPersonId, @ActorNameSnapshot, @Reason);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@OldStatus", SqlDbType.NVarChar, entity.OldStatus, size: 20);
        AddParameter(command, "@NewStatus", SqlDbType.NVarChar, entity.NewStatus, size: 20);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, entity.SpaceBlockingReasonId);
        AddParameter(command, "@ActorPersonId", SqlDbType.BigInt, entity.ActorPersonId);
        AddParameter(command, "@ActorNameSnapshot", SqlDbType.NVarChar, entity.ActorNameSnapshot, size: 200);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, TeacherSpaceStatusHistory entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherSpaceStatusHistory
            SET TeacherSpaceId = @TeacherSpaceId,
            OldStatus = @OldStatus,
            NewStatus = @NewStatus,
            SpaceBlockingReasonId = @SpaceBlockingReasonId,
            ActorPersonId = @ActorPersonId,
            ActorNameSnapshot = @ActorNameSnapshot,
            ChangedAt = @ChangedAt,
            Reason = @Reason
            WHERE TeacherSpaceStatusHistoryId = @TeacherSpaceStatusHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@OldStatus", SqlDbType.NVarChar, entity.OldStatus, size: 20);
        AddParameter(command, "@NewStatus", SqlDbType.NVarChar, entity.NewStatus, size: 20);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, entity.SpaceBlockingReasonId);
        AddParameter(command, "@ActorPersonId", SqlDbType.BigInt, entity.ActorPersonId);
        AddParameter(command, "@ActorNameSnapshot", SqlDbType.NVarChar, entity.ActorNameSnapshot, size: 200);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);
        AddParameter(command, "@TeacherSpaceStatusHistoryId", SqlDbType.BigInt, entity.TeacherSpaceStatusHistoryId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long teacherSpaceStatusHistoryId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSpaceStatusHistory
            WHERE TeacherSpaceStatusHistoryId = @TeacherSpaceStatusHistoryId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceStatusHistoryId", SqlDbType.BigInt, teacherSpaceStatusHistoryId);

        return command.ExecuteNonQuery() > 0;
    }

    private static TeacherSpaceStatusHistory MapTeacherSpaceStatusHistory(SqlDataReader reader)
    {
        return new TeacherSpaceStatusHistory
        {
            TeacherSpaceStatusHistoryId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            OldStatus = reader.GetString(2),
            NewStatus = reader.GetString(3),
            SpaceBlockingReasonId = reader.IsDBNull(4) ? null : reader.GetInt64(4),
            ActorPersonId = reader.IsDBNull(5) ? null : reader.GetInt64(5),
            ActorNameSnapshot = reader.IsDBNull(6) ? null : reader.GetString(6),
            ChangedAt = reader.GetDateTime(7),
            Reason = reader.IsDBNull(8) ? null : reader.GetString(8),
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
