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
    public static async Task<List<TeacherQuotaOverride>> GetAllAsync(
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
    public static async Task<List<TeacherQuotaOverride>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherQuotaOverride>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherQuotaOverrideId, TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId, ChangedAt
            FROM dbo.TeacherQuotaOverrides
            ORDER BY TeacherQuotaOverrideId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherQuotaOverride> items = new List<TeacherQuotaOverride>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherQuotaOverride(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherQuotaOverride?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherQuotaOverrideId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, teacherQuotaOverrideId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<TeacherQuotaOverride?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherQuotaOverrideId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, teacherQuotaOverrideId, cancellationToken);
    }

    private static async Task<TeacherQuotaOverride?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherQuotaOverrideId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherQuotaOverrideId, TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId, ChangedAt
            FROM dbo.TeacherQuotaOverrides
            WHERE TeacherQuotaOverrideId = @TeacherQuotaOverrideId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherQuotaOverrideId", SqlDbType.BigInt, teacherQuotaOverrideId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherQuotaOverride(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherQuotaOverrides and returns the generated TeacherQuotaOverrideId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherQuotaOverride entity, CancellationToken cancellationToken = default)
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
        TeacherQuotaOverride entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherQuotaOverride entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherQuotaOverrides (TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId)
            OUTPUT INSERTED.TeacherQuotaOverrideId
            VALUES (@TeacherSpaceId, @LimitType, @OverrideMode, @OverrideValue, @ChangedByPersonId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@LimitType", SqlDbType.NVarChar, entity.LimitType, size: 20);
        AddParameter(command, "@OverrideMode", SqlDbType.NVarChar, entity.OverrideMode, size: 20);
        AddParameter(command, "@OverrideValue", SqlDbType.Decimal, entity.OverrideValue, precision: 12, scale: 2);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);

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
        TeacherQuotaOverride entity, CancellationToken cancellationToken = default)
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
        TeacherQuotaOverride entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherQuotaOverride entity, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@LimitType", SqlDbType.NVarChar, entity.LimitType, size: 20);
        AddParameter(command, "@OverrideMode", SqlDbType.NVarChar, entity.OverrideMode, size: 20);
        AddParameter(command, "@OverrideValue", SqlDbType.Decimal, entity.OverrideValue, precision: 12, scale: 2);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@TeacherQuotaOverrideId", SqlDbType.BigInt, entity.TeacherQuotaOverrideId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherQuotaOverrideId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, teacherQuotaOverrideId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long teacherQuotaOverrideId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, teacherQuotaOverrideId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherQuotaOverrideId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherQuotaOverrides
            WHERE TeacherQuotaOverrideId = @TeacherQuotaOverrideId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherQuotaOverrideId", SqlDbType.BigInt, teacherQuotaOverrideId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndLimitType query.
    /// </summary>
    public static async Task<TeacherQuotaOverride?> GetByTeacherSpaceAndLimitTypeAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string limitType,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherQuotaOverrideId, TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId, ChangedAt
            FROM dbo.TeacherQuotaOverrides
            WHERE TeacherSpaceId = @TeacherSpaceId AND LimitType = @LimitType
            ORDER BY TeacherQuotaOverrideId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@LimitType", SqlDbType.NVarChar, limitType, size: 20);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherQuotaOverride(reader);
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndLimitType query.
    /// </summary>
    public static async Task<TeacherQuotaOverride?> GetByTeacherSpaceAndLimitTypeAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        string limitType,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT TeacherQuotaOverrideId, TeacherSpaceId, LimitType, OverrideMode, OverrideValue, ChangedByPersonId, ChangedAt
            FROM dbo.TeacherQuotaOverrides
            WHERE TeacherSpaceId = @TeacherSpaceId AND LimitType = @LimitType
            ORDER BY TeacherQuotaOverrideId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@LimitType", SqlDbType.NVarChar, limitType, size: 20);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherQuotaOverride(reader);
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
