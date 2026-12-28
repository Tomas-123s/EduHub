using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.DiscountCourses and provides ADO.NET operations for the table.
/// </summary>
public class DiscountCourse
{
    public long DiscountId { get; set; }

    public long CourseId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.DiscountCourses ordered by primary key.
    /// </summary>
    public static async Task<List<DiscountCourse>> GetAllAsync(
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
    public static async Task<List<DiscountCourse>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<DiscountCourse>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DiscountId, CourseId
            FROM dbo.DiscountCourses
            ORDER BY DiscountId, CourseId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<DiscountCourse> items = new List<DiscountCourse>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapDiscountCourse(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<DiscountCourse?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId, long courseId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, discountId, courseId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<DiscountCourse?> GetByIdAsync(
        DatabaseTransaction transaction,
        long discountId, long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, discountId, courseId, cancellationToken);
    }

    private static async Task<DiscountCourse?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long discountId, long courseId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DiscountId, CourseId
            FROM dbo.DiscountCourses
            WHERE DiscountId = @DiscountId AND CourseId = @CourseId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapDiscountCourse(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.DiscountCourses.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        DiscountCourse entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseTransaction transaction,
        DiscountCourse entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        DiscountCourse entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.DiscountCourses (DiscountId, CourseId)
            VALUES (@DiscountId, @CourseId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, entity.DiscountId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId, long courseId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, discountId, courseId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long discountId, long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, discountId, courseId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long discountId, long courseId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.DiscountCourses
            WHERE DiscountId = @DiscountId AND CourseId = @CourseId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCourseId query.
    /// </summary>
    public static async Task<List<DiscountCourse>> GetByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DiscountId, CourseId
            FROM dbo.DiscountCourses
            WHERE CourseId = @CourseId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<DiscountCourse> items = new List<DiscountCourse>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapDiscountCourse(reader));
        }

        return items;
    }

    private static DiscountCourse MapDiscountCourse(SqlDataReader reader)
    {
        return new DiscountCourse
        {
            DiscountId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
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
