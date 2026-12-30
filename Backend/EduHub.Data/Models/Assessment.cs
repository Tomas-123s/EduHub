using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Assessments and provides ADO.NET operations for the table.
/// </summary>
public class Assessment
{
    public long AssessmentId { get; set; }

    public long CourseId { get; set; }

    public long? CourseSectionId { get; set; }

    public long? LessonId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string AssessmentType { get; set; } = string.Empty;

    public bool IsPublished { get; set; } = false;

    public byte MaximumAttempts { get; set; } = 1;

    public short? TimeLimitMinutes { get; set; }

    public bool RandomizeQuestions { get; set; } = false;

    public bool RandomizeOptions { get; set; } = false;

    public DateTime? AvailableAt { get; set; }

    public DateTime? ClosedAt { get; set; }

    public DateTime? CorrectAnswersRevealedAt { get; set; }

    public long? CorrectAnswersRevealedByPersonId { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Assessments ordered by primary key.
    /// </summary>
    public static async Task<List<Assessment>> GetAllAsync(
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
    public static async Task<List<Assessment>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Assessment>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentId, CourseId, CourseSectionId, LessonId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId, CreatedAt, UpdatedAt
            FROM dbo.Assessments
            ORDER BY AssessmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Assessment> items = new List<Assessment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessment(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<Assessment?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, assessmentId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Assessment?> GetByIdAsync(
        DatabaseTransaction transaction,
        long assessmentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, assessmentId, cancellationToken);
    }

    private static async Task<Assessment?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentId, CourseId, CourseSectionId, LessonId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId, CreatedAt, UpdatedAt
            FROM dbo.Assessments
            WHERE AssessmentId = @AssessmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAssessment(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.Assessments and returns the generated AssessmentId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        Assessment entity, CancellationToken cancellationToken = default)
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
        Assessment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Assessment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Assessments (CourseId, CourseSectionId, LessonId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId)
            OUTPUT INSERTED.AssessmentId
            VALUES (@CourseId, @CourseSectionId, @LessonId, @Title, @Description, @AssessmentType, @IsPublished, @MaximumAttempts, @TimeLimitMinutes, @RandomizeQuestions, @RandomizeOptions, @AvailableAt, @ClosedAt, @CorrectAnswersRevealedAt, @CorrectAnswersRevealedByPersonId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, entity.LessonId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@AssessmentType", SqlDbType.NVarChar, entity.AssessmentType, size: 20);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@MaximumAttempts", SqlDbType.TinyInt, entity.MaximumAttempts);
        AddParameter(command, "@TimeLimitMinutes", SqlDbType.SmallInt, entity.TimeLimitMinutes);
        AddParameter(command, "@RandomizeQuestions", SqlDbType.Bit, entity.RandomizeQuestions);
        AddParameter(command, "@RandomizeOptions", SqlDbType.Bit, entity.RandomizeOptions);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);
        AddParameter(command, "@ClosedAt", SqlDbType.DateTime2, entity.ClosedAt);
        AddParameter(command, "@CorrectAnswersRevealedAt", SqlDbType.DateTime2, entity.CorrectAnswersRevealedAt);
        AddParameter(command, "@CorrectAnswersRevealedByPersonId", SqlDbType.BigInt, entity.CorrectAnswersRevealedByPersonId);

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
        Assessment entity, CancellationToken cancellationToken = default)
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
        Assessment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Assessment entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Assessments
            SET CourseId = @CourseId,
            CourseSectionId = @CourseSectionId,
            LessonId = @LessonId,
            Title = @Title,
            Description = @Description,
            AssessmentType = @AssessmentType,
            IsPublished = @IsPublished,
            MaximumAttempts = @MaximumAttempts,
            TimeLimitMinutes = @TimeLimitMinutes,
            RandomizeQuestions = @RandomizeQuestions,
            RandomizeOptions = @RandomizeOptions,
            AvailableAt = @AvailableAt,
            ClosedAt = @ClosedAt,
            CorrectAnswersRevealedAt = @CorrectAnswersRevealedAt,
            CorrectAnswersRevealedByPersonId = @CorrectAnswersRevealedByPersonId,
            UpdatedAt = SYSUTCDATETIME()
            WHERE AssessmentId = @AssessmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseSectionId", SqlDbType.BigInt, entity.CourseSectionId);
        AddParameter(command, "@LessonId", SqlDbType.BigInt, entity.LessonId);
        AddParameter(command, "@Title", SqlDbType.NVarChar, entity.Title, size: 200);
        AddParameter(command, "@Description", SqlDbType.NVarChar, entity.Description, size: -1);
        AddParameter(command, "@AssessmentType", SqlDbType.NVarChar, entity.AssessmentType, size: 20);
        AddParameter(command, "@IsPublished", SqlDbType.Bit, entity.IsPublished);
        AddParameter(command, "@MaximumAttempts", SqlDbType.TinyInt, entity.MaximumAttempts);
        AddParameter(command, "@TimeLimitMinutes", SqlDbType.SmallInt, entity.TimeLimitMinutes);
        AddParameter(command, "@RandomizeQuestions", SqlDbType.Bit, entity.RandomizeQuestions);
        AddParameter(command, "@RandomizeOptions", SqlDbType.Bit, entity.RandomizeOptions);
        AddParameter(command, "@AvailableAt", SqlDbType.DateTime2, entity.AvailableAt);
        AddParameter(command, "@ClosedAt", SqlDbType.DateTime2, entity.ClosedAt);
        AddParameter(command, "@CorrectAnswersRevealedAt", SqlDbType.DateTime2, entity.CorrectAnswersRevealedAt);
        AddParameter(command, "@CorrectAnswersRevealedByPersonId", SqlDbType.BigInt, entity.CorrectAnswersRevealedByPersonId);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, entity.AssessmentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long assessmentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, assessmentId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long assessmentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, assessmentId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long assessmentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Assessments
            WHERE AssessmentId = @AssessmentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AssessmentId", SqlDbType.BigInt, assessmentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByCourseId query.
    /// </summary>
    public static async Task<List<Assessment>> GetByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AssessmentId, CourseId, CourseSectionId, LessonId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId, CreatedAt, UpdatedAt
            FROM dbo.Assessments
            WHERE CourseId = @CourseId
            ORDER BY AssessmentId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Assessment> items = new List<Assessment>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAssessment(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one page of assessments in a course.
    /// </summary>
    public static async Task<(List<Assessment> Items, int TotalCount)> GetPageByCourseIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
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
            FROM dbo.Assessments
                WHERE CourseId = @CourseId;";

        const string pageSql = @"
            SELECT AssessmentId, CourseId, CourseSectionId, LessonId, Title, Description, AssessmentType, IsPublished, MaximumAttempts, TimeLimitMinutes, RandomizeQuestions, RandomizeOptions, AvailableAt, ClosedAt, CorrectAnswersRevealedAt, CorrectAnswersRevealedByPersonId, CreatedAt, UpdatedAt
            FROM dbo.Assessments
            WHERE CourseId = @CourseId
            ORDER BY CreatedAt DESC, AssessmentId DESC
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        int totalCount;
        await using (SqlCommand countCommand = new SqlCommand(countSql, connection))
        {
            AddParameter(countCommand, "@CourseId", SqlDbType.BigInt, courseId);
            object? countResult = await countCommand.ExecuteScalarAsync(cancellationToken);
            totalCount = countResult is null || countResult == DBNull.Value ? 0 : Convert.ToInt32(countResult);
        }

        List<Assessment> items = new List<Assessment>();
        await using (SqlCommand command = new SqlCommand(pageSql, connection))
        {
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@Offset", SqlDbType.Int, offset);
        AddParameter(command, "@PageSize", SqlDbType.Int, pageSize);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(MapAssessment(reader));
            }
        }

        return (items, totalCount);
    }

    private static Assessment MapAssessment(SqlDataReader reader)
    {
        return new Assessment
        {
            AssessmentId = reader.GetInt64(0),
            CourseId = reader.GetInt64(1),
            CourseSectionId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
            LessonId = reader.IsDBNull(3) ? null : reader.GetInt64(3),
            Title = reader.GetString(4),
            Description = reader.IsDBNull(5) ? null : reader.GetString(5),
            AssessmentType = reader.GetString(6),
            IsPublished = reader.GetBoolean(7),
            MaximumAttempts = reader.GetByte(8),
            TimeLimitMinutes = reader.IsDBNull(9) ? null : reader.GetInt16(9),
            RandomizeQuestions = reader.GetBoolean(10),
            RandomizeOptions = reader.GetBoolean(11),
            AvailableAt = reader.IsDBNull(12) ? null : reader.GetDateTime(12),
            ClosedAt = reader.IsDBNull(13) ? null : reader.GetDateTime(13),
            CorrectAnswersRevealedAt = reader.IsDBNull(14) ? null : reader.GetDateTime(14),
            CorrectAnswersRevealedByPersonId = reader.IsDBNull(15) ? null : reader.GetInt64(15),
            CreatedAt = reader.GetDateTime(16),
            UpdatedAt = reader.GetDateTime(17),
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
