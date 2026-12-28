using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseStudyYears and provides ADO.NET operations for the table.
/// </summary>
public class CourseStudyYear
{
    public long CourseId { get; set; }

    public byte StudyYearId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseStudyYears ordered by primary key.
    /// </summary>
    public static async Task<List<CourseStudyYear>> GetAllAsync(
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
    public static async Task<List<CourseStudyYear>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CourseStudyYear>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseId, StudyYearId
            FROM dbo.CourseStudyYears
            ORDER BY CourseId, StudyYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CourseStudyYear> items = new List<CourseStudyYear>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseStudyYear(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CourseStudyYear?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId, byte studyYearId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, courseId, studyYearId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CourseStudyYear?> GetByIdAsync(
        DatabaseTransaction transaction,
        long courseId, byte studyYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, courseId, studyYearId, cancellationToken);
    }

    private static async Task<CourseStudyYear?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseId, byte studyYearId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseId, StudyYearId
            FROM dbo.CourseStudyYears
            WHERE CourseId = @CourseId AND StudyYearId = @StudyYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseStudyYear(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseStudyYears.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CourseStudyYear entity, CancellationToken cancellationToken = default)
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
        CourseStudyYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseStudyYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseStudyYears (CourseId, StudyYearId)
            VALUES (@CourseId, @StudyYearId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, entity.StudyYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId, byte studyYearId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, courseId, studyYearId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long courseId, byte studyYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, courseId, studyYearId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseId, byte studyYearId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CourseStudyYears
            WHERE CourseId = @CourseId AND StudyYearId = @StudyYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCourseId query.
    /// </summary>
    public static async Task<List<CourseStudyYear>> GetByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseId, StudyYearId
            FROM dbo.CourseStudyYears
            WHERE CourseId = @CourseId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseStudyYear> items = new List<CourseStudyYear>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseStudyYear(reader));
        }

        return items;
    }

    private static CourseStudyYear MapCourseStudyYear(SqlDataReader reader)
    {
        return new CourseStudyYear
        {
            CourseId = reader.GetInt64(0),
            StudyYearId = reader.GetByte(1),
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
