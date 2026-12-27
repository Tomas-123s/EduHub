using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherQuotaOverrides and provides ADO.NET operations for the table.
/// </summary>
public class TeacherQuotaOverride
{
    public long TeacherQuotaOverrideId { get; set; }

    public long TeacherSpaceId { get; set; }

    public string LimitType { get; set; } = string.Empty;

    public string OverrideMode { get; set; } = string.Empty;

    public decimal? OverrideValue { get; set; }

    public long ChangedByPersonId { get; set; }

    public DateTime ChangedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherQuotaOverrides ordered by primary key.
    /// </summary>
    public static List<TeacherQuotaOverride> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT TeacherQuotaOverrideId, TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId, ChangedAt
            FROM dbo.TeacherQuotaOverrides
            ORDER BY TeacherQuotaOverrideId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherQuotaOverride> items = new List<TeacherQuotaOverride>();
        while (reader.Read())
        {
            items.Add(MapTeacherQuotaOverride(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherQuotaOverride? GetById(DatabaseConnectionFactory connectionFactory, long teacherQuotaOverrideId)
    {
        const string sql = @"
            SELECT TeacherQuotaOverrideId, TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId, ChangedAt
            FROM dbo.TeacherQuotaOverrides
            WHERE TeacherQuotaOverrideId = @TeacherQuotaOverrideId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherQuotaOverrideId", SqlDbType.BigInt, teacherQuotaOverrideId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherQuotaOverride(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherQuotaOverrides and returns the generated TeacherQuotaOverrideId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, TeacherQuotaOverride entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherQuotaOverrides (TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId)
            OUTPUT INSERTED.TeacherQuotaOverrideId
            VALUES (@TeacherSpaceId, @LimitType, @OverrideMode, @OverrideValue, @ChangedByPersonId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@LimitType", SqlDbType.NVarChar, entity.LimitType, size: 20);
        AddParameter(command, "@OverrideMode", SqlDbType.NVarChar, entity.OverrideMode, size: 20);
        AddParameter(command, "@OverrideValue", SqlDbType.Decimal, entity.OverrideValue, precision: 12, scale: 2);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, TeacherQuotaOverride entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherQuotaOverrides
            SET TeacherSpaceId = @TeacherSpaceId,
            LimitType = @LimitType,
            OverrideMode = @OverrideMode,
            OverrideValue = @OverrideValue,
            ChangedByPersonId = @ChangedByPersonId,
            ChangedAt = @ChangedAt
            WHERE TeacherQuotaOverrideId = @TeacherQuotaOverrideId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@LimitType", SqlDbType.NVarChar, entity.LimitType, size: 20);
        AddParameter(command, "@OverrideMode", SqlDbType.NVarChar, entity.OverrideMode, size: 20);
        AddParameter(command, "@OverrideValue", SqlDbType.Decimal, entity.OverrideValue, precision: 12, scale: 2);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@TeacherQuotaOverrideId", SqlDbType.BigInt, entity.TeacherQuotaOverrideId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long teacherQuotaOverrideId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherQuotaOverrides
            WHERE TeacherQuotaOverrideId = @TeacherQuotaOverrideId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherQuotaOverrideId", SqlDbType.BigInt, teacherQuotaOverrideId);

        return command.ExecuteNonQuery() > 0;
    }

    private static TeacherQuotaOverride MapTeacherQuotaOverride(SqlDataReader reader)
    {
        return new TeacherQuotaOverride
        {
            TeacherQuotaOverrideId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            LimitType = reader.GetString(2),
            OverrideMode = reader.GetString(3),
            OverrideValue = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
            ChangedByPersonId = reader.GetInt64(5),
            ChangedAt = reader.GetDateTime(6),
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
