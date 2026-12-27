using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherSubscriptions and provides ADO.NET operations for the table.
/// </summary>
public class TeacherSubscription
{
    public long TeacherSubscriptionId { get; set; }

    public long TeacherSpaceId { get; set; }

    public long TeacherPlanId { get; set; }

    public DateTime StartedAt { get; set; }

    public DateTime ExpiresAt { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherSubscriptions ordered by primary key.
    /// </summary>
    public static List<TeacherSubscription> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            ORDER BY TeacherSubscriptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherSubscription> items = new List<TeacherSubscription>();
        while (reader.Read())
        {
            items.Add(MapTeacherSubscription(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherSubscription? GetById(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionId)
    {
        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherSubscription(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSubscriptions and returns the generated TeacherSubscriptionId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, TeacherSubscription entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSubscriptions (TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status)
            OUTPUT INSERTED.TeacherSubscriptionId
            VALUES (@TeacherSpaceId, @TeacherPlanId, @StartedAt, @ExpiresAt, @Status);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, entity.TeacherPlanId);
        AddParameter(command, "@StartedAt", SqlDbType.DateTime2, entity.StartedAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, TeacherSubscription entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherSubscriptions
            SET TeacherSpaceId = @TeacherSpaceId,
            TeacherPlanId = @TeacherPlanId,
            StartedAt = @StartedAt,
            ExpiresAt = @ExpiresAt,
            Status = @Status
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, entity.TeacherPlanId);
        AddParameter(command, "@StartedAt", SqlDbType.DateTime2, entity.StartedAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSubscriptions
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        return command.ExecuteNonQuery() > 0;
    }

    private static TeacherSubscription MapTeacherSubscription(SqlDataReader reader)
    {
        return new TeacherSubscription
        {
            TeacherSubscriptionId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            TeacherPlanId = reader.GetInt64(2),
            StartedAt = reader.GetDateTime(3),
            ExpiresAt = reader.GetDateTime(4),
            Status = reader.GetString(5),
            CreatedAt = reader.GetDateTime(6),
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
