using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.SpaceBlockingReasons and provides ADO.NET operations for the table.
/// </summary>
public class SpaceBlockingReason
{
    public long SpaceBlockingReasonId { get; set; }

    public long TeacherSpaceId { get; set; }

    public string ReasonType { get; set; } = string.Empty;

    public string Status { get; set; } = "Active";

    public long? MonthlyCommissionStatementId { get; set; }

    public long? TeacherSubscriptionId { get; set; }

    public long? SpacePreservationRecordId { get; set; }

    public string? Details { get; set; }

    public DateTime CreatedAt { get; set; }

    public long? CreatedByPersonId { get; set; }

    public DateTime? ResolvedAt { get; set; }

    public long? ResolvedByPersonId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.SpaceBlockingReasons ordered by primary key.
    /// </summary>
    public static List<SpaceBlockingReason> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            ORDER BY SpaceBlockingReasonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<SpaceBlockingReason> items = new List<SpaceBlockingReason>();
        while (reader.Read())
        {
            items.Add(MapSpaceBlockingReason(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static SpaceBlockingReason? GetById(DatabaseConnectionFactory connectionFactory, long spaceBlockingReasonId)
    {
        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            WHERE SpaceBlockingReasonId = @SpaceBlockingReasonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, spaceBlockingReasonId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapSpaceBlockingReason(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.SpaceBlockingReasons and returns the generated SpaceBlockingReasonId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, SpaceBlockingReason entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpaceBlockingReasons (TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedByPersonId, ResolvedAt, ResolvedByPersonId)
            OUTPUT INSERTED.SpaceBlockingReasonId
            VALUES (@TeacherSpaceId, @ReasonType, @Status, @MonthlyCommissionStatementId, @TeacherSubscriptionId, @SpacePreservationRecordId, @Details, @CreatedByPersonId, @ResolvedAt, @ResolvedByPersonId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@ReasonType", SqlDbType.NVarChar, entity.ReasonType, size: 30);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);
        AddParameter(command, "@SpacePreservationRecordId", SqlDbType.BigInt, entity.SpacePreservationRecordId);
        AddParameter(command, "@Details", SqlDbType.NVarChar, entity.Details, size: 1000);
        AddParameter(command, "@CreatedByPersonId", SqlDbType.BigInt, entity.CreatedByPersonId);
        AddParameter(command, "@ResolvedAt", SqlDbType.DateTime2, entity.ResolvedAt);
        AddParameter(command, "@ResolvedByPersonId", SqlDbType.BigInt, entity.ResolvedByPersonId);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, SpaceBlockingReason entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.SpaceBlockingReasons
            SET TeacherSpaceId = @TeacherSpaceId,
            ReasonType = @ReasonType,
            Status = @Status,
            MonthlyCommissionStatementId = @MonthlyCommissionStatementId,
            TeacherSubscriptionId = @TeacherSubscriptionId,
            SpacePreservationRecordId = @SpacePreservationRecordId,
            Details = @Details,
            CreatedByPersonId = @CreatedByPersonId,
            ResolvedAt = @ResolvedAt,
            ResolvedByPersonId = @ResolvedByPersonId
            WHERE SpaceBlockingReasonId = @SpaceBlockingReasonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@ReasonType", SqlDbType.NVarChar, entity.ReasonType, size: 30);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);
        AddParameter(command, "@SpacePreservationRecordId", SqlDbType.BigInt, entity.SpacePreservationRecordId);
        AddParameter(command, "@Details", SqlDbType.NVarChar, entity.Details, size: 1000);
        AddParameter(command, "@CreatedByPersonId", SqlDbType.BigInt, entity.CreatedByPersonId);
        AddParameter(command, "@ResolvedAt", SqlDbType.DateTime2, entity.ResolvedAt);
        AddParameter(command, "@ResolvedByPersonId", SqlDbType.BigInt, entity.ResolvedByPersonId);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, entity.SpaceBlockingReasonId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long spaceBlockingReasonId)
    {
        const string sql = @"
            DELETE FROM dbo.SpaceBlockingReasons
            WHERE SpaceBlockingReasonId = @SpaceBlockingReasonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, spaceBlockingReasonId);

        return command.ExecuteNonQuery() > 0;
    }

    private static SpaceBlockingReason MapSpaceBlockingReason(SqlDataReader reader)
    {
        return new SpaceBlockingReason
        {
            SpaceBlockingReasonId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            ReasonType = reader.GetString(2),
            Status = reader.GetString(3),
            MonthlyCommissionStatementId = reader.IsDBNull(4) ? null : reader.GetInt64(4),
            TeacherSubscriptionId = reader.IsDBNull(5) ? null : reader.GetInt64(5),
            SpacePreservationRecordId = reader.IsDBNull(6) ? null : reader.GetInt64(6),
            Details = reader.IsDBNull(7) ? null : reader.GetString(7),
            CreatedAt = reader.GetDateTime(8),
            CreatedByPersonId = reader.IsDBNull(9) ? null : reader.GetInt64(9),
            ResolvedAt = reader.IsDBNull(10) ? null : reader.GetDateTime(10),
            ResolvedByPersonId = reader.IsDBNull(11) ? null : reader.GetInt64(11),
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
