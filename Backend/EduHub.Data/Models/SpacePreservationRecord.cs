using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.SpacePreservationRecords and provides ADO.NET operations for the table.
/// </summary>
public class SpacePreservationRecord
{
    public long SpacePreservationRecordId { get; set; }

    public long? TeacherSpaceId { get; set; }

    public long TeacherSpaceIdSnapshot { get; set; }

    public string TeacherSpaceNameSnapshot { get; set; } = string.Empty;

    public long TeacherPersonIdSnapshot { get; set; }

    public string TeacherNameSnapshot { get; set; } = string.Empty;

    public string TeacherPhoneSnapshot { get; set; } = string.Empty;

    public long AcademicYearId { get; set; }

    public decimal PreservationPriceSnapshot { get; set; }

    public short GracePeriodDaysSnapshot { get; set; }

    public DateTime GraceEndsAt { get; set; }

    public string Status { get; set; } = "Required";

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.SpacePreservationRecords ordered by primary key.
    /// </summary>
    public static List<SpacePreservationRecord> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            ORDER BY SpacePreservationRecordId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<SpacePreservationRecord> items = new List<SpacePreservationRecord>();
        while (reader.Read())
        {
            items.Add(MapSpacePreservationRecord(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static SpacePreservationRecord? GetById(DatabaseConnectionFactory connectionFactory, long spacePreservationRecordId)
    {
        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            WHERE SpacePreservationRecordId = @SpacePreservationRecordId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpacePreservationRecordId", SqlDbType.BigInt, spacePreservationRecordId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapSpacePreservationRecord(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.SpacePreservationRecords and returns the generated SpacePreservationRecordId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, SpacePreservationRecord entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpacePreservationRecords (TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, ConfirmedAt)
            OUTPUT INSERTED.SpacePreservationRecordId
            VALUES (@TeacherSpaceId, @TeacherSpaceIdSnapshot, @TeacherSpaceNameSnapshot, @TeacherPersonIdSnapshot, @TeacherNameSnapshot, @TeacherPhoneSnapshot, @AcademicYearId, @PreservationPriceSnapshot, @GracePeriodDaysSnapshot, @GraceEndsAt, @Status, @ConfirmedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherSpaceNameSnapshot", SqlDbType.NVarChar, entity.TeacherSpaceNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);
        AddParameter(command, "@PreservationPriceSnapshot", SqlDbType.Decimal, entity.PreservationPriceSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@GracePeriodDaysSnapshot", SqlDbType.SmallInt, entity.GracePeriodDaysSnapshot);
        AddParameter(command, "@GraceEndsAt", SqlDbType.DateTime2, entity.GraceEndsAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 25);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, SpacePreservationRecord entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.SpacePreservationRecords
            SET TeacherSpaceId = @TeacherSpaceId,
            TeacherSpaceIdSnapshot = @TeacherSpaceIdSnapshot,
            TeacherSpaceNameSnapshot = @TeacherSpaceNameSnapshot,
            TeacherPersonIdSnapshot = @TeacherPersonIdSnapshot,
            TeacherNameSnapshot = @TeacherNameSnapshot,
            TeacherPhoneSnapshot = @TeacherPhoneSnapshot,
            AcademicYearId = @AcademicYearId,
            PreservationPriceSnapshot = @PreservationPriceSnapshot,
            GracePeriodDaysSnapshot = @GracePeriodDaysSnapshot,
            GraceEndsAt = @GraceEndsAt,
            Status = @Status,
            ConfirmedAt = @ConfirmedAt
            WHERE SpacePreservationRecordId = @SpacePreservationRecordId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherSpaceNameSnapshot", SqlDbType.NVarChar, entity.TeacherSpaceNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);
        AddParameter(command, "@PreservationPriceSnapshot", SqlDbType.Decimal, entity.PreservationPriceSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@GracePeriodDaysSnapshot", SqlDbType.SmallInt, entity.GracePeriodDaysSnapshot);
        AddParameter(command, "@GraceEndsAt", SqlDbType.DateTime2, entity.GraceEndsAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 25);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);
        AddParameter(command, "@SpacePreservationRecordId", SqlDbType.BigInt, entity.SpacePreservationRecordId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long spacePreservationRecordId)
    {
        const string sql = @"
            DELETE FROM dbo.SpacePreservationRecords
            WHERE SpacePreservationRecordId = @SpacePreservationRecordId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpacePreservationRecordId", SqlDbType.BigInt, spacePreservationRecordId);

        return command.ExecuteNonQuery() > 0;
    }

    private static SpacePreservationRecord MapSpacePreservationRecord(SqlDataReader reader)
    {
        return new SpacePreservationRecord
        {
            SpacePreservationRecordId = reader.GetInt64(0),
            TeacherSpaceId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            TeacherSpaceIdSnapshot = reader.GetInt64(2),
            TeacherSpaceNameSnapshot = reader.GetString(3),
            TeacherPersonIdSnapshot = reader.GetInt64(4),
            TeacherNameSnapshot = reader.GetString(5),
            TeacherPhoneSnapshot = reader.GetString(6),
            AcademicYearId = reader.GetInt64(7),
            PreservationPriceSnapshot = reader.GetDecimal(8),
            GracePeriodDaysSnapshot = reader.GetInt16(9),
            GraceEndsAt = reader.GetDateTime(10),
            Status = reader.GetString(11),
            CreatedAt = reader.GetDateTime(12),
            ConfirmedAt = reader.IsDBNull(13) ? null : reader.GetDateTime(13),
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
