using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseEnrollments and provides ADO.NET operations for the table.
/// </summary>
public class CourseEnrollment
{
    public long CourseEnrollmentId { get; set; }

    public long CourseId { get; set; }

    public long SpaceMemberId { get; set; }

    public string Mode { get; set; } = string.Empty;

    public string Status { get; set; } = "Pending";

    public DateTime EnrolledAt { get; set; }

    public DateTime? EndedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseEnrollments ordered by primary key.
    /// </summary>
    public static async Task<List<CourseEnrollment>> GetAllAsync(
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
    public static async Task<List<CourseEnrollment>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CourseEnrollment>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            ORDER BY CourseEnrollmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CourseEnrollment> items = new List<CourseEnrollment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseEnrollment(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CourseEnrollment?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, courseEnrollmentId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CourseEnrollment?> GetByIdAsync(
        DatabaseTransaction transaction,
        long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, courseEnrollmentId, cancellationToken);
    }

    private static async Task<CourseEnrollment?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            WHERE CourseEnrollmentId = @CourseEnrollmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseEnrollment(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseEnrollments and returns the generated CourseEnrollmentId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CourseEnrollment entity, CancellationToken cancellationToken = default)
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
        CourseEnrollment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseEnrollment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseEnrollments (CourseId, SpaceMemberId, Mode, Status, EndedAt)
            OUTPUT INSERTED.CourseEnrollmentId
            VALUES (@CourseId, @SpaceMemberId, @Mode, @Status, @EndedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@Mode", SqlDbType.NVarChar, entity.Mode, size: 10);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);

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
        CourseEnrollment entity, CancellationToken cancellationToken = default)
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
        CourseEnrollment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseEnrollment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CourseEnrollments
            SET CourseId = @CourseId,
            SpaceMemberId = @SpaceMemberId,
            Mode = @Mode,
            Status = @Status,
            EnrolledAt = @EnrolledAt,
            EndedAt = @EndedAt
            WHERE CourseEnrollmentId = @CourseEnrollmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, entity.SpaceMemberId);
        AddParameter(command, "@Mode", SqlDbType.NVarChar, entity.Mode, size: 10);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@EnrolledAt", SqlDbType.DateTime2, entity.EnrolledAt);
        AddParameter(command, "@EndedAt", SqlDbType.DateTime2, entity.EndedAt);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, entity.CourseEnrollmentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, courseEnrollmentId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, courseEnrollmentId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseEnrollmentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CourseEnrollments
            WHERE CourseEnrollmentId = @CourseEnrollmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseEnrollmentId", SqlDbType.BigInt, courseEnrollmentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetBySpaceMemberId query.
    /// </summary>
    public static async Task<List<CourseEnrollment>> GetBySpaceMemberIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            WHERE SpaceMemberId = @SpaceMemberId
            ORDER BY CourseEnrollmentId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseEnrollment> items = new List<CourseEnrollment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseEnrollment(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByCourseAndSpaceMember query.
    /// </summary>
    public static async Task<List<CourseEnrollment>> GetByCourseAndSpaceMemberAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long spaceMemberId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            WHERE CourseId = @CourseId AND SpaceMemberId = @SpaceMemberId
            ORDER BY CourseEnrollmentId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseEnrollment> items = new List<CourseEnrollment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseEnrollment(reader));
        }

        return items;
    }


    /// <summary>
    /// Runs the GetByCourseAndSpaceMember query.
    /// </summary>
    public static async Task<List<CourseEnrollment>> GetByCourseAndSpaceMemberAsync(
        DatabaseTransaction transaction,
        long courseId,
        long spaceMemberId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            WHERE CourseId = @CourseId AND SpaceMemberId = @SpaceMemberId
            ORDER BY CourseEnrollmentId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseEnrollment> items = new List<CourseEnrollment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseEnrollment(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one page of enrollments for a member, newest first.
    /// </summary>
    public static async Task<(List<CourseEnrollment> Items, int TotalCount)> GetPageBySpaceMemberIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long spaceMemberId,
        int offset,
        int pageSize,
        CancellationToken cancellationToken = default)
    {
        if (offset < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offset), "Offset cannot be negative.");
        }

        if (pageSize < 1 || pageSize > 200)
        {
            throw new ArgumentOutOfRangeException(nameof(pageSize), "Page size must be between 1 and 200.");
        }

        const string countSql = @"
            SELECT COUNT(*)
            FROM dbo.CourseEnrollments
                WHERE SpaceMemberId = @SpaceMemberId;";

        const string pageSql = @"
            SELECT CourseEnrollmentId, CourseId, SpaceMemberId, Mode, Status, EnrolledAt, EndedAt
            FROM dbo.CourseEnrollments
            WHERE SpaceMemberId = @SpaceMemberId
            ORDER BY EnrolledAt DESC, CourseEnrollmentId DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        int totalCount;
        await using (SqlCommand countCommand = new SqlCommand(countSql, connection))
        {
            AddParameter(countCommand, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);
            object? countResult = await countCommand.ExecuteScalarAsync(cancellationToken);
            totalCount = countResult is null || countResult == DBNull.Value ? 0 : Convert.ToInt32(countResult);
        }

        List<CourseEnrollment> items = new List<CourseEnrollment>();
        await using (SqlCommand command = new SqlCommand(pageSql, connection))
        {
        AddParameter(command, "@SpaceMemberId", SqlDbType.BigInt, spaceMemberId);
        AddParameter(command, "@Offset", SqlDbType.Int, offset);
        AddParameter(command, "@PageSize", SqlDbType.Int, pageSize);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(MapCourseEnrollment(reader));
            }
        }

        return (items, totalCount);
    }

    private static CourseEnrollment MapCourseEnrollment(SqlDataReader reader)
    {
        return new CourseEnrollment
        {
            CourseEnrollmentId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            SpaceMemberId = reader.GetInt64(2),
            Mode = reader.GetString(3),
            Status = reader.GetString(4),
            EnrolledAt = reader.GetDateTime(5),
            EndedAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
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
