using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.SpaceMembers and provides ADO.NET operations for the table.
/// </summary>
public class SpaceMember
{
    public long SpaceMemberId { get; set; }

    public long TeacherSpaceId { get; set; }

    public long PersonId { get; set; }

    public long RoleId { get; set; }

    public string Status { get; set; } = "Active";

    public DateTime JoinedAt { get; set; }

    public DateTime? EndedAt { get; set; }

    public DateTime? AccessExpiresAt { get; set; }

    public string? FullName { get; set; }

    public string? AccountType { get; set; }

    public string? TeacherSpaceName { get; set; }

    /// <summary>
    /// Returns all rows from dbo.SpaceMembers ordered by primary key.
    /// </summary>
    public static async Task<List<SpaceMember>> GetAllAsync(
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
    public static async Task<List<SpaceMember>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<SpaceMember>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt, AccessExpiresAt
            FROM dbo.SpaceMembers
            ORDER BY SpaceMemberId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<SpaceMember> items = new List<SpaceMember>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceMember(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Counts Active members in a TeacherSpace that have a StudentProfile.
    /// </summary>
    public static async Task<int> CountActiveStudentsByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.SpaceMembers sm
            INNER JOIN dbo.StudentProfiles sp ON sp.PersonId = sm.PersonId
            WHERE sm.TeacherSpaceId = @TeacherSpaceId AND sm.Status = N'Active'
              AND (sm.AccessExpiresAt IS NULL OR sm.AccessExpiresAt > SYSUTCDATETIME());";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is null || result == DBNull.Value ? 0 : Convert.ToInt32(result);
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<SpaceMember?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, spaceMemberId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<SpaceMember?> GetByIdAsync(
        DatabaseTransaction transaction,
        long spaceMemberId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, spaceMemberId, cancellationToken);
    }

    private static async Task<SpaceMember?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spaceMemberId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt, AccessExpiresAt
            FROM dbo.SpaceMembers
            WHERE SpaceMemberId = @SpaceMemberId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpaceMember(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.SpaceMembers and returns the generated SpaceMemberId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        SpaceMember entity, CancellationToken cancellationToken = default)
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
        SpaceMember entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpaceMember entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.SpaceMembers (TeacherSpaceId, PersonId, RoleId, Status, EndedAt, AccessExpiresAt)
            OUTPUT INSERTED.SpaceMemberId
            VALUES (@TeacherSpaceId, @PersonId, @RoleId, @Status, @EndedAt, @AccessExpiresAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);
        AddParameter(command, "@AccessExpiresAt", SqlDbType.DateTime2, entity.AccessExpiresAt);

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
        SpaceMember entity, CancellationToken cancellationToken = default)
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
        SpaceMember entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        SpaceMember entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.SpaceMembers
            SET TeacherSpaceId = @TeacherSpaceId,
            PersonId = @PersonId,
            RoleId = @RoleId,
            Status = @Status,
            JoinedAt = @JoinedAt,
            EndedAt = @EndedAt,
            AccessExpiresAt = @AccessExpiresAt
            WHERE SpaceMemberId = @SpaceMemberId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);
        AddParameter(command, "@RoleId", SqlDbType.BigInt, entity.RoleId);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@JoinedAt", SqlDbType.DateTime2, entity.JoinedAt);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);
        AddParameter(command, "@AccessExpiresAt", SqlDbType.DateTime2, entity.AccessExpiresAt);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, spaceMemberId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long spaceMemberId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, spaceMemberId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long spaceMemberId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.SpaceMembers
            WHERE SpaceMemberId = @SpaceMemberId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpaceMember>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT sm.SpaceMemberId, sm.TeacherSpaceId, sm.PersonId, sm.RoleId, sm.Status,
                   sm.JoinedAt, sm.EndedAt, sm.AccessExpiresAt, p.FullName, ua.AccountType
            FROM dbo.SpaceMembers sm
            LEFT JOIN dbo.People p ON p.PersonId = sm.PersonId
            LEFT JOIN dbo.UserAccounts ua ON ua.PersonId = sm.PersonId
            WHERE sm.TeacherSpaceId = @TeacherSpaceId
            ORDER BY sm.SpaceMemberId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceMember> items = new List<SpaceMember>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceMember(reader));
        }

        return items;
    }

    public static async Task<List<SpaceMember>> GetByPersonIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT sm.SpaceMemberId, sm.TeacherSpaceId, sm.PersonId, sm.RoleId, sm.Status,
                   sm.JoinedAt, sm.EndedAt, sm.AccessExpiresAt, p.FullName, ua.AccountType, ts.Name
            FROM dbo.SpaceMembers sm
            INNER JOIN dbo.TeacherSpaces ts ON ts.TeacherSpaceId = sm.TeacherSpaceId
            LEFT JOIN dbo.People p ON p.PersonId = sm.PersonId
            LEFT JOIN dbo.UserAccounts ua ON ua.PersonId = sm.PersonId
            WHERE sm.PersonId = @PersonId
            ORDER BY sm.SpaceMemberId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        List<SpaceMember> results = new List<SpaceMember>();
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            SpaceMember member = MapSpaceMember(reader);
            member.TeacherSpaceName = reader.IsDBNull(10) ? null : reader.GetString(10);
            results.Add(member);
        }

        return results;
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<SpaceMember>> GetActiveByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt, AccessExpiresAt
            FROM dbo.SpaceMembers
            WHERE TeacherSpaceId = @TeacherSpaceId AND Status = N'Active'
              AND (AccessExpiresAt IS NULL OR AccessExpiresAt > SYSUTCDATETIME())
            ORDER BY SpaceMemberId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceMember> items = new List<SpaceMember>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceMember(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndPersonId query.
    /// </summary>
    public static async Task<List<SpaceMember>> GetByTeacherSpaceAndPersonIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt, AccessExpiresAt
            FROM dbo.SpaceMembers
            WHERE TeacherSpaceId = @TeacherSpaceId AND PersonId = @PersonId
            ORDER BY SpaceMemberId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceMember> items = new List<SpaceMember>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceMember(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceAndPersonId query.
    /// </summary>
    public static async Task<List<SpaceMember>> GetByTeacherSpaceAndPersonIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt, AccessExpiresAt
            FROM dbo.SpaceMembers
            WHERE TeacherSpaceId = @TeacherSpaceId AND PersonId = @PersonId
            ORDER BY SpaceMemberId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<SpaceMember> items = new List<SpaceMember>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapSpaceMember(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceAndPersonId query.
    /// </summary>
    public static async Task<SpaceMember?> GetActiveByTeacherSpaceAndPersonIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt, AccessExpiresAt
            FROM dbo.SpaceMembers
            WHERE TeacherSpaceId = @TeacherSpaceId AND PersonId = @PersonId AND Status = N'Active'
              AND (AccessExpiresAt IS NULL OR AccessExpiresAt > SYSUTCDATETIME())
            ORDER BY SpaceMemberId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpaceMember(reader);
    }

    /// <summary>
    /// Runs the GetActiveByTeacherSpaceAndPersonId query.
    /// </summary>
    public static async Task<SpaceMember?> GetActiveByTeacherSpaceAndPersonIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        long personId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT SpaceMemberId, TeacherSpaceId, PersonId, RoleId, Status, JoinedAt, EndedAt, AccessExpiresAt
            FROM dbo.SpaceMembers
            WHERE TeacherSpaceId = @TeacherSpaceId AND PersonId = @PersonId AND Status = N'Active'
              AND (AccessExpiresAt IS NULL OR AccessExpiresAt > SYSUTCDATETIME())
            ORDER BY SpaceMemberId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapSpaceMember(reader);
    }

    /// <summary>
    /// Ends an expired, time-limited membership before a new coupon membership is added.
    /// </summary>
    public static async Task<int> EndExpiredMembershipAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        long personId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            UPDATE dbo.SpaceMembers
            SET Status = N'Ended', EndedAt = AccessExpiresAt
            WHERE TeacherSpaceId = @TeacherSpaceId AND PersonId = @PersonId
              AND Status = N'Active' AND AccessExpiresAt IS NOT NULL
              AND AccessExpiresAt <= @NowUtc;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);
        AddParameter(command, "@NowUtc", SqlDbType.DateTime2, nowUtc);
        return await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static SpaceMember MapSpaceMember(SqlDataReader reader)
    {
        return new SpaceMember
        {
            SpaceMemberId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            PersonId = reader.GetInt64(2),
            RoleId = reader.GetInt64(3),
            Status = reader.GetString(4),
            JoinedAt = reader.GetDateTime(5),
            EndedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            AccessExpiresAt = reader.FieldCount > 7 && !reader.IsDBNull(7) ? reader.GetDateTime(7) : null,
            FullName = reader.FieldCount > 8 && !reader.IsDBNull(8) ? reader.GetString(8) : null,
            AccountType = reader.FieldCount > 9 && !reader.IsDBNull(9) ? reader.GetString(9) : null,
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
