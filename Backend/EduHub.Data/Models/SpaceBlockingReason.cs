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
    public static async Task<List<SpaceBlockingReason>> GetAllAsync(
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
    public static async Task<List<SpaceBlockingReason>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<SpaceBlockingReason>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            ORDER BY SpaceBlockingReasonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<SpaceBlockingReason> items = new List<SpaceBlockingReason>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceBlockingReason(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<SpaceBlockingReason?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceBlockingReasonId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, spaceBlockingReasonId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<SpaceBlockingReason?> GetByIdAsync(
        DatabaseTransaction transaction,
        long spaceBlockingReasonId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, spaceBlockingReasonId, cancellationToken);
    }

    private static async Task<SpaceBlockingReason?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spaceBlockingReasonId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            WHERE SpaceBlockingReasonId = @SpaceBlockingReasonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, spaceBlockingReasonId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpaceBlockingReason(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.SpaceBlockingReasons and returns the generated SpaceBlockingReasonId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        SpaceBlockingReason entity, CancellationToken cancellationToken = default)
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
        SpaceBlockingReason entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpaceBlockingReason entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpaceBlockingReasons (TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedByPersonId, ResolvedAt, ResolvedByPersonId)
            OUTPUT INSERTED.SpaceBlockingReasonId
            VALUES (@TeacherSpaceId, @ReasonType, @Status, @MonthlyCommissionStatementId, @TeacherSubscriptionId, @SpacePreservationRecordId, @Details, @CreatedByPersonId, @ResolvedAt, @ResolvedByPersonId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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
        SpaceBlockingReason entity, CancellationToken cancellationToken = default)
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
        SpaceBlockingReason entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpaceBlockingReason entity, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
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

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceBlockingReasonId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, spaceBlockingReasonId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long spaceBlockingReasonId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, spaceBlockingReasonId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spaceBlockingReasonId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.SpaceBlockingReasons
            WHERE SpaceBlockingReasonId = @SpaceBlockingReasonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceBlockingReasonId", SqlDbType.BigInt, spaceBlockingReasonId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpaceBlockingReason>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY SpaceBlockingReasonId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceBlockingReason> items = new List<SpaceBlockingReason>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceBlockingReason(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpaceBlockingReason>> GetByTeacherSpaceIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY SpaceBlockingReasonId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceBlockingReason> items = new List<SpaceBlockingReason>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceBlockingReason(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpaceBlockingReason>> GetActiveByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            WHERE TeacherSpaceId = @TeacherSpaceId AND Status = N'Active'
            ORDER BY SpaceBlockingReasonId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceBlockingReason> items = new List<SpaceBlockingReason>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceBlockingReason(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpaceBlockingReason>> GetActiveByTeacherSpaceIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT SpaceBlockingReasonId, TeacherSpaceId, ReasonType, Status, MonthlyCommissionStatementId, TeacherSubscriptionId, SpacePreservationRecordId, Details, CreatedAt, CreatedByPersonId, ResolvedAt, ResolvedByPersonId
            FROM dbo.SpaceBlockingReasons
            WHERE TeacherSpaceId = @TeacherSpaceId AND Status = N'Active'
            ORDER BY SpaceBlockingReasonId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceBlockingReason> items = new List<SpaceBlockingReason>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceBlockingReason(reader));
        }

        return items;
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
