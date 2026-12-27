using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseCommissionSettings and provides ADO.NET operations for the table.
/// </summary>
public class CourseCommissionSetting
{
    public long CourseCommissionSettingId { get; set; }

    public long? CourseId { get; set; }

    public long CourseIdSnapshot { get; set; }

    public string CourseTitleSnapshot { get; set; } = string.Empty;

    public long TeacherSpaceIdSnapshot { get; set; }

    public string CommissionType { get; set; } = string.Empty;

    public decimal CommissionValue { get; set; }

    public DateTime EffectiveFrom { get; set; }

    public DateTime? EffectiveTo { get; set; }

    public long ConfiguredByPersonId { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseCommissionSettings ordered by primary key.
    /// </summary>
    public static List<CourseCommissionSetting> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CourseCommissionSettingId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId, CreatedAt
            FROM dbo.CourseCommissionSettings
            ORDER BY CourseCommissionSettingId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<CourseCommissionSetting> items = new List<CourseCommissionSetting>();
        while (reader.Read())
        {
            items.Add(MapCourseCommissionSetting(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static CourseCommissionSetting? GetById(DatabaseConnectionFactory connectionFactory, long courseCommissionSettingId)
    {
        const string sql = @"
            SELECT CourseCommissionSettingId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId, CreatedAt
            FROM dbo.CourseCommissionSettings
            WHERE CourseCommissionSettingId = @CourseCommissionSettingId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseCommissionSettingId", SqlDbType.BigInt, courseCommissionSettingId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCourseCommissionSetting(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseCommissionSettings and returns the generated CourseCommissionSettingId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, CourseCommissionSetting entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseCommissionSettings (CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId)
            OUTPUT INSERTED.CourseCommissionSettingId
            VALUES (@CourseId, @CourseIdSnapshot, @CourseTitleSnapshot, @TeacherSpaceIdSnapshot, @CommissionType, @CommissionValue, @EffectiveFrom, @EffectiveTo, @ConfiguredByPersonId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@CommissionType", SqlDbType.NVarChar, entity.CommissionType, size: 20);
        AddParameter(command, "@CommissionValue", SqlDbType.Decimal, entity.CommissionValue, precision: 12, scale: 2);
        AddParameter(command, "@EffectiveFrom", SqlDbType.DateTime2, entity.EffectiveFrom);
        AddParameter(command, "@EffectiveTo", SqlDbType.DateTime2, entity.EffectiveTo);
        AddParameter(command, "@ConfiguredByPersonId", SqlDbType.BigInt, entity.ConfiguredByPersonId);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, CourseCommissionSetting entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CourseCommissionSettings
            SET CourseId = @CourseId,
            CourseIdSnapshot = @CourseIdSnapshot,
            CourseTitleSnapshot = @CourseTitleSnapshot,
            TeacherSpaceIdSnapshot = @TeacherSpaceIdSnapshot,
            CommissionType = @CommissionType,
            CommissionValue = @CommissionValue,
            EffectiveFrom = @EffectiveFrom,
            EffectiveTo = @EffectiveTo,
            ConfiguredByPersonId = @ConfiguredByPersonId
            WHERE CourseCommissionSettingId = @CourseCommissionSettingId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@CommissionType", SqlDbType.NVarChar, entity.CommissionType, size: 20);
        AddParameter(command, "@CommissionValue", SqlDbType.Decimal, entity.CommissionValue, precision: 12, scale: 2);
        AddParameter(command, "@EffectiveFrom", SqlDbType.DateTime2, entity.EffectiveFrom);
        AddParameter(command, "@EffectiveTo", SqlDbType.DateTime2, entity.EffectiveTo);
        AddParameter(command, "@ConfiguredByPersonId", SqlDbType.BigInt, entity.ConfiguredByPersonId);
        AddParameter(command, "@CourseCommissionSettingId", SqlDbType.BigInt, entity.CourseCommissionSettingId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long courseCommissionSettingId)
    {
        const string sql = @"
            DELETE FROM dbo.CourseCommissionSettings
            WHERE CourseCommissionSettingId = @CourseCommissionSettingId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseCommissionSettingId", SqlDbType.BigInt, courseCommissionSettingId);

        return command.ExecuteNonQuery() > 0;
    }

    private static CourseCommissionSetting MapCourseCommissionSetting(SqlDataReader reader)
    {
        return new CourseCommissionSetting
        {
            CourseCommissionSettingId = reader.GetInt64(0),
            CourseId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            CourseIdSnapshot = reader.GetInt64(2),
            CourseTitleSnapshot = reader.GetString(3),
            TeacherSpaceIdSnapshot = reader.GetInt64(4),
            CommissionType = reader.GetString(5),
            CommissionValue = reader.GetDecimal(6),
            EffectiveFrom = reader.GetDateTime(7),
            EffectiveTo = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
            ConfiguredByPersonId = reader.GetInt64(9),
            CreatedAt = reader.GetDateTime(10),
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
