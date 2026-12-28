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
    public static async Task<List<SpacePreservationRecord>> GetAllAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetAllCoreAsync(connection, null, cancellationToken);
    }

    /// <summary>
    /// Runs GetAll inside an existing database transaction.
    /// </summary>
    public static async Task<List<SpacePreservationRecord>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<SpacePreservationRecord>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            ORDER BY SpacePreservationRecordId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<SpacePreservationRecord> items = new List<SpacePreservationRecord>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpacePreservationRecord(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<SpacePreservationRecord?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, spacePreservationRecordId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<SpacePreservationRecord?> GetByIdAsync(
        DatabaseTransaction transaction,
        long spacePreservationRecordId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, spacePreservationRecordId, cancellationToken);
    }

    private static async Task<SpacePreservationRecord?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spacePreservationRecordId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            WHERE SpacePreservationRecordId = @SpacePreservationRecordId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpacePreservationRecordId", SqlDbType.BigInt, spacePreservationRecordId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpacePreservationRecord(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.SpacePreservationRecords and returns the generated SpacePreservationRecordId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        SpacePreservationRecord entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        SpacePreservationRecord entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpacePreservationRecord entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpacePreservationRecords (TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, ConfirmedAt)
            OUTPUT INSERTED.SpacePreservationRecordId
            VALUES (@TeacherSpaceId, @TeacherSpaceIdSnapshot, @TeacherSpaceNameSnapshot, @TeacherPersonIdSnapshot, @TeacherNameSnapshot, @TeacherPhoneSnapshot, @AcademicYearId, @PreservationPriceSnapshot, @GracePeriodDaysSnapshot, @GraceEndsAt, @Status, @ConfirmedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        SpacePreservationRecord entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Update inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseTransaction transaction,
        SpacePreservationRecord entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpacePreservationRecord entity, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long spacePreservationRecordId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, spacePreservationRecordId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long spacePreservationRecordId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, spacePreservationRecordId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spacePreservationRecordId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.SpacePreservationRecords
            WHERE SpacePreservationRecordId = @SpacePreservationRecordId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpacePreservationRecordId", SqlDbType.BigInt, spacePreservationRecordId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndAcademicYear query.
    /// </summary>
    public static async Task<SpacePreservationRecord?> GetByTeacherSpaceAndAcademicYearAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long academicYearId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            WHERE TeacherSpaceIdSnapshot = @TeacherSpaceId AND AcademicYearId = @AcademicYearId
            ORDER BY SpacePreservationRecordId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, academicYearId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpacePreservationRecord(reader);
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndAcademicYear query.
    /// </summary>
    public static async Task<SpacePreservationRecord?> GetByTeacherSpaceAndAcademicYearAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        long academicYearId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            WHERE TeacherSpaceIdSnapshot = @TeacherSpaceId AND AcademicYearId = @AcademicYearId
            ORDER BY SpacePreservationRecordId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, academicYearId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpacePreservationRecord(reader);
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpacePreservationRecord>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            WHERE TeacherSpaceIdSnapshot = @TeacherSpaceId
            ORDER BY CreatedAt DESC, SpacePreservationRecordId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpacePreservationRecord> items = new List<SpacePreservationRecord>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpacePreservationRecord(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpacePreservationRecord>> GetByTeacherSpaceIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT SpacePreservationRecordId, TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, AcademicYearId, PreservationPriceSnapshot, GracePeriodDaysSnapshot, GraceEndsAt, Status, CreatedAt, ConfirmedAt
            FROM dbo.SpacePreservationRecords
            WHERE TeacherSpaceIdSnapshot = @TeacherSpaceId
            ORDER BY CreatedAt DESC, SpacePreservationRecordId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpacePreservationRecord> items = new List<SpacePreservationRecord>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpacePreservationRecord(reader));
        }

        return items;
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
