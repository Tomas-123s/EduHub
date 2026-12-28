using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseSections and provides ADO.NET operations for the table.
/// </summary>
public class CourseSection
{
    public long CourseSectionId { get; set; }

    public long CourseId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public int SortOrder { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseSections ordered by primary key.
    /// </summary>
    public static async Task<List<CourseSection>> GetAllAsync(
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
    public static async Task<List<CourseSection>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CourseSection>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseSectionId, CourseId, Title, Description, SortOrder
            FROM dbo.CourseSections
            ORDER BY CourseSectionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CourseSection> items = new List<CourseSection>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseSection(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CourseSection?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, courseSectionId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CourseSection?> GetByIdAsync(
        DatabaseTransaction transaction,
        long courseSectionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, courseSectionId, cancellationToken);
    }

    private static async Task<CourseSection?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseSectionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseSectionId, CourseId, Title, Description, SortOrder
            FROM dbo.CourseSections
            WHERE CourseSectionId = @CourseSectionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, courseSectionId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseSection(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseSections and returns the generated CourseSectionId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CourseSection entity, CancellationToken cancellationToken = default)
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
        CourseSection entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseSection entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseSections (CourseId, Title, Description, SortOrder)
            OUTPUT INSERTED.CourseSectionId
            VALUES (@CourseId, @Title, @Description, @SortOrder);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);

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
        CourseSection entity, CancellationToken cancellationToken = default)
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
        CourseSection entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseSection entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CourseSections
            SET CourseId = @CourseId,
            Title = @Title,
            Description = @Description,
            SortOrder = @SortOrder
            WHERE CourseSectionId = @CourseSectionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@SortOrder", SqlDbType.Int, entity.SortOrder);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseSectionId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, courseSectionId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long courseSectionId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, courseSectionId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseSectionId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CourseSections
            WHERE CourseSectionId = @CourseSectionId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, courseSectionId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCourseId query.
    /// </summary>
    public static async Task<List<CourseSection>> GetByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseSectionId, CourseId, Title, Description, SortOrder
            FROM dbo.CourseSections
            WHERE CourseId = @CourseId
            ORDER BY SortOrder, CourseSectionId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseSection> items = new List<CourseSection>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseSection(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the OrderUsed query.
    /// </summary>
    public static async Task<bool> OrderUsedAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        int sortOrder,
        long? excludeCourseSectionId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CASE WHEN EXISTS (
                SELECT 1
                FROM dbo.CourseSections
                WHERE CourseId = @CourseId AND SortOrder = @SortOrder AND (@ExcludeCourseSectionId IS NULL OR CourseSectionId <> @ExcludeCourseSectionId)
            ) THEN 1 ELSE 0 END;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@SortOrder", SqlDbType.Int, sortOrder);
        AddParameter(command, "@ExcludeCourseSectionId", SqlDbType.BigInt, excludeCourseSectionId);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return result is not null && result != DBNull.Value && Convert.ToInt32(result) == 1;
    }

    private static CourseSection MapCourseSection(SqlDataReader reader)
    {
        return new CourseSection
        {
            CourseSectionId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            SortOrder = reader.GetInt32(4),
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
