using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Courses and provides ADO.NET operations for the table.
/// </summary>
public class Course
{
    public long CourseId { get; set; }

    public long TeacherSpaceId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public decimal OriginalPrice { get; set; }

    public bool IsPublished { get; set; } = false;

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    public bool IsDeleted { get; set; } = false;

    public DateTime? DeletedAt { get; set; }

    public bool HasImage { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Courses ordered by primary key.
    /// </summary>
    public static async Task<List<Course>> GetAllAsync(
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
    public static async Task<List<Course>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Course>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseId, TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, CreatedAt, UpdatedAt, IsDeleted, DeletedAt,
                   CASE WHEN CourseImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasImage
            FROM dbo.Courses
            ORDER BY CourseId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Course> items = new List<Course>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourse(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<Course?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, courseId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Course?> GetByIdAsync(
        DatabaseTransaction transaction,
        long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, courseId, cancellationToken);
    }

    private static async Task<Course?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseId, TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, CreatedAt, UpdatedAt, IsDeleted, DeletedAt,
                   CASE WHEN CourseImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasImage
            FROM dbo.Courses
            WHERE CourseId = @CourseId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourse(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.Courses and returns the generated CourseId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        Course entity, CancellationToken cancellationToken = default)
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
        Course entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Course entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Courses (TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, IsDeleted, DeletedAt)
            OUTPUT INSERTED.CourseId
            VALUES (@TeacherSpaceId, @Title, @Description, @OriginalPrice, @IsPublished, @IsDeleted, @DeletedAt);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@OriginalPrice", SqlDbType.Decimal, entity.OriginalPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@IsDeleted", SqlDbType.Bit, entity.IsDeleted);
        AddParameter(command, "@DeletedAt", SqlDbType.DateTime2, entity.DeletedAt);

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
        Course entity, CancellationToken cancellationToken = default)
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
        Course entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Course entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Courses
            SET TeacherSpaceId = @TeacherSpaceId,
            Title = @Title,
            Description = @Description,
            OriginalPrice = @OriginalPrice,
            IsPublished = @IsPublished,
            IsDeleted = @IsDeleted,
            DeletedAt = @DeletedAt,
            UpdatedAt = SYSUTCDATETIME()
            WHERE CourseId = @CourseId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@OriginalPrice", SqlDbType.Decimal, entity.OriginalPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@IsDeleted", SqlDbType.Bit, entity.IsDeleted);
        AddParameter(command, "@DeletedAt", SqlDbType.DateTime2, entity.DeletedAt);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, courseId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long courseId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, courseId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Courses
            WHERE CourseId = @CourseId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<Course>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseId, TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, CreatedAt, UpdatedAt, IsDeleted, DeletedAt,
                   CASE WHEN CourseImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasImage
            FROM dbo.Courses
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY CourseId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Course> items = new List<Course>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourse(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByTeacherSpaceId query.
    /// </summary>
    public static async Task<List<Course>> GetByTeacherSpaceIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT CourseId, TeacherSpaceId, Title, Description, OriginalPrice, IsPublished, CreatedAt, UpdatedAt, IsDeleted, DeletedAt,
                   CASE WHEN CourseImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasImage
            FROM dbo.Courses
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY CourseId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Course> items = new List<Course>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourse(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one page of non-deleted courses in a TeacherSpace.
    /// </summary>
    public static async Task<(List<Course> Items, int TotalCount)> GetPageByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        bool publishedOnly,
        int offset,
        int pageSize,
        byte? studyYearId = null,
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
            FROM dbo.Courses c
            WHERE c.TeacherSpaceId = @TeacherSpaceId
              AND c.IsDeleted = 0
              AND (@PublishedOnly = 0 OR c.IsPublished = 1)
              AND (@StudyYearId IS NULL OR EXISTS (
                    SELECT 1 FROM dbo.CourseStudyYears csy
                    WHERE csy.CourseId = c.CourseId AND csy.StudyYearId = @StudyYearId
              ));";

        const string pageSql = @"
            SELECT c.CourseId, c.TeacherSpaceId, c.Title, c.Description, c.OriginalPrice, c.IsPublished, c.CreatedAt, c.UpdatedAt, c.IsDeleted, c.DeletedAt,
                   CASE WHEN c.CourseImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasImage
            FROM dbo.Courses c
            WHERE c.TeacherSpaceId = @TeacherSpaceId
              AND c.IsDeleted = 0
              AND (@PublishedOnly = 0 OR c.IsPublished = 1)
              AND (@StudyYearId IS NULL OR EXISTS (
                    SELECT 1 FROM dbo.CourseStudyYears csy
                    WHERE csy.CourseId = c.CourseId AND csy.StudyYearId = @StudyYearId
              ))
            ORDER BY c.CourseId
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        int totalCount;
        await using (SqlCommand countCommand = new SqlCommand(countSql, connection))
        {
            AddParameter(countCommand, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
            AddParameter(countCommand, "@PublishedOnly", SqlDbType.Bit, publishedOnly);
            AddParameter(countCommand, "@StudyYearId", SqlDbType.TinyInt, studyYearId);
            object? countResult = await countCommand.ExecuteScalarAsync(cancellationToken);
            totalCount = countResult is null || countResult == DBNull.Value ? 0 : Convert.ToInt32(countResult);
        }

        List<Course> items = new List<Course>();
        await using (SqlCommand command = new SqlCommand(pageSql, connection))
        {
            AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
            AddParameter(command, "@PublishedOnly", SqlDbType.Bit, publishedOnly);
            AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);
            AddParameter(command, "@Offset", SqlDbType.Int, offset);
            AddParameter(command, "@PageSize", SqlDbType.Int, pageSize);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(MapCourse(reader));
            }
        }

        return (items, totalCount);
    }

    public static async Task<bool> UpdateImageAsync(DatabaseConnectionFactory connectionFactory, long courseId, byte[] imageData, string contentType, CancellationToken cancellationToken = default)
    {
        const string sql = @"UPDATE dbo.Courses SET CourseImageData = @ImageData, CourseImageContentType = @ContentType, UpdatedAt = SYSUTCDATETIME() WHERE CourseId = @CourseId AND IsDeleted = 0;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@CourseId", SqlDbType.BigInt).Value = courseId;
        SqlParameter image = command.Parameters.Add("@ImageData", SqlDbType.VarBinary, -1);
        image.Value = imageData;
        command.Parameters.Add("@ContentType", SqlDbType.NVarChar, 100).Value = contentType;
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    public static async Task<(byte[] Data, string ContentType)?> GetImageAsync(DatabaseConnectionFactory connectionFactory, long courseId, CancellationToken cancellationToken = default)
    {
        const string sql = @"SELECT CourseImageData, CourseImageContentType FROM dbo.Courses WHERE CourseId = @CourseId AND IsDeleted = 0 AND CourseImageData IS NOT NULL;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@CourseId", SqlDbType.BigInt).Value = courseId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? ((byte[])reader.GetValue(0), reader.GetString(1))
            : null;
    }

    private static Course MapCourse(SqlDataReader reader)
    {
        return new Course
        {
            CourseId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            Title = reader.GetString(2),
            Description = reader.IsDBNull(3) ? null : reader.GetString(3),
            OriginalPrice = reader.GetDecimal(4),
            IsPublished = reader.GetBoolean(5),
            CreatedAt = reader.GetDateTime(6),
            UpdatedAt = reader.GetDateTime(7),
            IsDeleted = reader.GetBoolean(8),
            DeletedAt = reader.IsDBNull(9) ? null : reader.GetDateTime(9),
            HasImage = reader.FieldCount > 10 && reader.GetBoolean(10),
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
