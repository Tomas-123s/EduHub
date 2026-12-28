using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherPosts and provides ADO.NET operations for the table.
/// </summary>
public class TeacherPost
{
    public long TeacherPostId { get; set; }

    public long TeacherSpaceId { get; set; }

    public long CreatedByPersonId { get; set; }

    public string Content { get; set; } = string.Empty;

    public string Audience { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherPosts ordered by primary key.
    /// </summary>
    public static async Task<List<TeacherPost>> GetAllAsync(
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
    public static async Task<List<TeacherPost>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherPost>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherPostId, TeacherSpaceId, CreatedByPersonId, Content, Audience, CreatedAt, UpdatedAt
            FROM dbo.TeacherPosts
            ORDER BY TeacherPostId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherPost> items = new List<TeacherPost>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherPost(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherPost?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPostId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, teacherPostId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<TeacherPost?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherPostId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, teacherPostId, cancellationToken);
    }

    private static async Task<TeacherPost?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherPostId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherPostId, TeacherSpaceId, CreatedByPersonId, Content, Audience, CreatedAt, UpdatedAt
            FROM dbo.TeacherPosts
            WHERE TeacherPostId = @TeacherPostId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherPostId", SqlDbType.BigInt, teacherPostId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherPost(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherPosts and returns the generated TeacherPostId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherPost entity, CancellationToken cancellationToken = default)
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
        TeacherPost entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherPost entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherPosts (TeacherSpaceId, CreatedByPersonId, Content, Audience)
            OUTPUT INSERTED.TeacherPostId
            VALUES (@TeacherSpaceId, @CreatedByPersonId, @Content, @Audience);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@CreatedByPersonId", SqlDbType.BigInt, entity.CreatedByPersonId);
        AddParameter(command, "@Content", SqlDbType.NVarChar, entity.Content, size: -1);
        AddParameter(command, "@Audience", SqlDbType.NVarChar, entity.Audience, size: 20);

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
        TeacherPost entity, CancellationToken cancellationToken = default)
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
        TeacherPost entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherPost entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherPosts
            SET TeacherSpaceId = @TeacherSpaceId,
            CreatedByPersonId = @CreatedByPersonId,
            Content = @Content,
            Audience = @Audience,
            UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherPostId = @TeacherPostId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@CreatedByPersonId", SqlDbType.BigInt, entity.CreatedByPersonId);
        AddParameter(command, "@Content", SqlDbType.NVarChar, entity.Content, size: -1);
        AddParameter(command, "@Audience", SqlDbType.NVarChar, entity.Audience, size: 20);
        AddParameter(command, "@TeacherPostId", SqlDbType.BigInt, entity.TeacherPostId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPostId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, teacherPostId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long teacherPostId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, teacherPostId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherPostId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherPosts
            WHERE TeacherPostId = @TeacherPostId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherPostId", SqlDbType.BigInt, teacherPostId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<TeacherPost>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherPostId, TeacherSpaceId, CreatedByPersonId, Content, Audience, CreatedAt, UpdatedAt
            FROM dbo.TeacherPosts
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY CreatedAt DESC, TeacherPostId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherPost> items = new List<TeacherPost>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherPost(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<TeacherPost>> GetByTeacherSpaceIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT TeacherPostId, TeacherSpaceId, CreatedByPersonId, Content, Audience, CreatedAt, UpdatedAt
            FROM dbo.TeacherPosts
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY CreatedAt DESC, TeacherPostId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherPost> items = new List<TeacherPost>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherPost(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one page of posts in a TeacherSpace, newest first.
    /// </summary>
    public static async Task<(List<TeacherPost> Items, int TotalCount)> GetPageByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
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
            FROM dbo.TeacherPosts
                WHERE TeacherSpaceId = @TeacherSpaceId;";

        const string pageSql = @"
            SELECT TeacherPostId, TeacherSpaceId, CreatedByPersonId, Content, Audience, CreatedAt, UpdatedAt
            FROM dbo.TeacherPosts
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY CreatedAt DESC, TeacherPostId DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        int totalCount;
        await using (SqlCommand countCommand = new SqlCommand(countSql, connection))
        {
            AddParameter(countCommand, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
            object? countResult = await countCommand.ExecuteScalarAsync(cancellationToken);
            totalCount = countResult is null || countResult == DBNull.Value ? 0 : Convert.ToInt32(countResult);
        }

        List<TeacherPost> items = new List<TeacherPost>();
        await using (SqlCommand command = new SqlCommand(pageSql, connection))
        {
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@Offset", SqlDbType.Int, offset);
        AddParameter(command, "@PageSize", SqlDbType.Int, pageSize);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(MapTeacherPost(reader));
            }
        }

        return (items, totalCount);
    }

    private static TeacherPost MapTeacherPost(SqlDataReader reader)
    {
        return new TeacherPost
        {
            TeacherPostId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            CreatedByPersonId = reader.GetInt64(2),
            Content = reader.GetString(3),
            Audience = reader.GetString(4),
            CreatedAt = reader.GetDateTime(5),
            UpdatedAt = reader.GetDateTime(6),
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
