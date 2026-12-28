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
    public static async Task<List<CourseCommissionSetting>> GetAllAsync(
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
    public static async Task<List<CourseCommissionSetting>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CourseCommissionSetting>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionSettingId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId, CreatedAt
            FROM dbo.CourseCommissionSettings
            ORDER BY CourseCommissionSettingId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CourseCommissionSetting> items = new List<CourseCommissionSetting>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseCommissionSetting(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CourseCommissionSetting?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseCommissionSettingId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, courseCommissionSettingId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CourseCommissionSetting?> GetByIdAsync(
        DatabaseTransaction transaction,
        long courseCommissionSettingId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, courseCommissionSettingId, cancellationToken);
    }

    private static async Task<CourseCommissionSetting?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseCommissionSettingId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionSettingId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId, CreatedAt
            FROM dbo.CourseCommissionSettings
            WHERE CourseCommissionSettingId = @CourseCommissionSettingId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseCommissionSettingId", SqlDbType.BigInt, courseCommissionSettingId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseCommissionSetting(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseCommissionSettings and returns the generated CourseCommissionSettingId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CourseCommissionSetting entity, CancellationToken cancellationToken = default)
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
        CourseCommissionSetting entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseCommissionSetting entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseCommissionSettings (CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId)
            OUTPUT INSERTED.CourseCommissionSettingId
            VALUES (@CourseId, @CourseIdSnapshot, @CourseTitleSnapshot, @TeacherSpaceIdSnapshot, @CommissionType, @CommissionValue, @EffectiveFrom, @EffectiveTo, @ConfiguredByPersonId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@CommissionType", SqlDbType.NVarChar, entity.CommissionType, size: 20);
        AddParameter(command, "@CommissionValue", SqlDbType.Decimal, entity.CommissionValue, precision: 12, scale: 2);
        AddParameter(command, "@EffectiveFrom", SqlDbType.DateTime2, entity.EffectiveFrom);
        AddParameter(command, "@EffectiveTo", SqlDbType.DateTime2, entity.EffectiveTo);
        AddParameter(command, "@ConfiguredByPersonId", SqlDbType.BigInt, entity.ConfiguredByPersonId);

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
        CourseCommissionSetting entity, CancellationToken cancellationToken = default)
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
        CourseCommissionSetting entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseCommissionSetting entity, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseCommissionSettingId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, courseCommissionSettingId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long courseCommissionSettingId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, courseCommissionSettingId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseCommissionSettingId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CourseCommissionSettings
            WHERE CourseCommissionSettingId = @CourseCommissionSettingId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseCommissionSettingId", SqlDbType.BigInt, courseCommissionSettingId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCourseId query.
    /// </summary>
    public static async Task<List<CourseCommissionSetting>> GetByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionSettingId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId, CreatedAt
            FROM dbo.CourseCommissionSettings
            WHERE CourseId = @CourseId
            ORDER BY EffectiveFrom DESC, CourseCommissionSettingId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseCommissionSetting> items = new List<CourseCommissionSetting>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseCommissionSetting(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row using the GetCurrentByCourseId lookup, or null when no row exists.
    /// </summary>
    public static async Task<CourseCommissionSetting?> GetCurrentByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionSettingId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId, CreatedAt
            FROM dbo.CourseCommissionSettings
            WHERE CourseId = @CourseId AND EffectiveTo IS NULL
            ORDER BY EffectiveFrom DESC, CourseCommissionSettingId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseCommissionSetting(reader);
    }

    /// <summary>
    /// Runs GetCurrentByCourseId inside an existing database transaction.
    /// </summary>
    public static async Task<CourseCommissionSetting?> GetCurrentByCourseIdAsync(
        DatabaseTransaction transaction,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT CourseCommissionSettingId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, TeacherSpaceIdSnapshot, CommissionType, CommissionValue, EffectiveFrom, EffectiveTo, ConfiguredByPersonId, CreatedAt
            FROM dbo.CourseCommissionSettings
            WHERE CourseId = @CourseId AND EffectiveTo IS NULL
            ORDER BY EffectiveFrom DESC, CourseCommissionSettingId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseCommissionSetting(reader);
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
