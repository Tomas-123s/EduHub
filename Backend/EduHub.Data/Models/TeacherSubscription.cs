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
    public static async Task<List<TeacherSubscription>> GetAllAsync(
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
    public static async Task<List<TeacherSubscription>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherSubscription>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            ORDER BY TeacherSubscriptionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherSubscription> items = new List<TeacherSubscription>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSubscription(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherSubscription?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, teacherSubscriptionId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<TeacherSubscription?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, teacherSubscriptionId, cancellationToken);
    }

    private static async Task<TeacherSubscription?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscription(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSubscriptions and returns the generated TeacherSubscriptionId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherSubscription entity, CancellationToken cancellationToken = default)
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
        TeacherSubscription entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSubscription entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSubscriptions (TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status)
            OUTPUT INSERTED.TeacherSubscriptionId
            VALUES (@TeacherSpaceId, @TeacherPlanId, @StartedAt, @ExpiresAt, @Status);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, entity.TeacherPlanId);
        AddParameter(command, "@StartedAt", SqlDbType.DateTime2, entity.StartedAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);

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
        TeacherSubscription entity, CancellationToken cancellationToken = default)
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
        TeacherSubscription entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSubscription entity, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, entity.TeacherPlanId);
        AddParameter(command, "@StartedAt", SqlDbType.DateTime2, entity.StartedAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, teacherSubscriptionId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, teacherSubscriptionId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSubscriptionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSubscriptions
            WHERE TeacherSubscriptionId = @TeacherSubscriptionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceId query.
    /// </summary>
    public static async Task<TeacherSubscription?> GetActiveByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSpaceId = @TeacherSpaceId AND Status = N'Active'
            ORDER BY TeacherSubscriptionId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscription(reader);
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceId query.
    /// </summary>
    public static async Task<TeacherSubscription?> GetActiveByTeacherSpaceIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSpaceId = @TeacherSpaceId AND Status = N'Active'
            ORDER BY TeacherSubscriptionId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscription(reader);
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<TeacherSubscription>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY TeacherSubscriptionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherSubscription> items = new List<TeacherSubscription>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSubscription(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<TeacherSubscription>> GetByTeacherSpaceIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY TeacherSubscriptionId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherSubscription> items = new List<TeacherSubscription>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSubscription(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceIdExcluding query.
    /// </summary>
    public static async Task<TeacherSubscription?> GetActiveByTeacherSpaceIdExcludingAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSpaceId = @TeacherSpaceId AND Status = N'Active' AND TeacherSubscriptionId <> @TeacherSubscriptionId
            ORDER BY TeacherSubscriptionId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscription(reader);
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceIdExcluding query.
    /// </summary>
    public static async Task<TeacherSubscription?> GetActiveByTeacherSpaceIdExcludingAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        long teacherSubscriptionId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT TeacherSubscriptionId, TeacherSpaceId, TeacherPlanId, StartedAt, ExpiresAt, Status, CreatedAt
            FROM dbo.TeacherSubscriptions
            WHERE TeacherSpaceId = @TeacherSpaceId AND Status = N'Active' AND TeacherSubscriptionId <> @TeacherSubscriptionId
            ORDER BY TeacherSubscriptionId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, teacherSubscriptionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSubscription(reader);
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
