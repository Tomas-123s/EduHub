using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherSpaces and provides ADO.NET operations for the table.
/// </summary>
public class TeacherSpace
{
    public long TeacherSpaceId { get; set; }

    public long OwnerPersonId { get; set; }

    public string? OwnerFullName { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Status { get; set; } = "Active";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherSpaces ordered by primary key.
    /// </summary>
    public static async Task<List<TeacherSpace>> GetAllAsync(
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
    public static async Task<List<TeacherSpace>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherSpace>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSpaceId, OwnerPersonId, Name, Status, CreatedAt, UpdatedAt, Description
            FROM dbo.TeacherSpaces
            ORDER BY TeacherSpaceId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherSpace> items = new List<TeacherSpace>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherSpace(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherSpace?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, teacherSpaceId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<TeacherSpace?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, teacherSpaceId, cancellationToken);
    }

    private static async Task<TeacherSpace?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSpaceId, OwnerPersonId, Name, Status, CreatedAt, UpdatedAt, Description
            FROM dbo.TeacherSpaces
            WHERE TeacherSpaceId = @TeacherSpaceId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSpace(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSpaces and returns the generated TeacherSpaceId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherSpace entity, CancellationToken cancellationToken = default)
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
        TeacherSpace entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSpace entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSpaces (OwnerPersonId, Name, Status)
            OUTPUT INSERTED.TeacherSpaceId
            VALUES (@OwnerPersonId, @Name, @Status);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@OwnerPersonId", SqlDbType.BigInt, entity.OwnerPersonId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 200);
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
        TeacherSpace entity, CancellationToken cancellationToken = default)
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
        TeacherSpace entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherSpace entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherSpaces
            SET OwnerPersonId = @OwnerPersonId,
            Name = @Name,
            Status = @Status,
            UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherSpaceId = @TeacherSpaceId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@OwnerPersonId", SqlDbType.BigInt, entity.OwnerPersonId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 200);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, teacherSpaceId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, teacherSpaceId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherSpaceId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSpaces
            WHERE TeacherSpaceId = @TeacherSpaceId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByOwnerPersonId query.
    /// </summary>
    public static async Task<TeacherSpace?> GetByOwnerPersonIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long ownerPersonId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherSpaceId, OwnerPersonId, Name, Status, CreatedAt, UpdatedAt, Description
            FROM dbo.TeacherSpaces
            WHERE OwnerPersonId = @OwnerPersonId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@OwnerPersonId", SqlDbType.BigInt, ownerPersonId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherSpace(reader);
    }

    /// <summary>
    /// Returns one page of TeacherSpaces ordered by primary key.
    /// </summary>
    public static async Task<(List<TeacherSpace> Items, int TotalCount)> GetPageAsync(
        DatabaseConnectionFactory connectionFactory,
        int offset,
        int pageSize,
        string? search,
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
            FROM dbo.TeacherSpaces ts
            INNER JOIN dbo.People p ON p.PersonId = ts.OwnerPersonId
            WHERE @Search IS NULL OR ts.Name LIKE N'%' + @Search + N'%'
               OR p.FullName LIKE N'%' + @Search + N'%'
               OR TRY_CONVERT(BIGINT, @Search) = ts.TeacherSpaceId
               OR TRY_CONVERT(BIGINT, @Search) = ts.OwnerPersonId;";

        const string pageSql = @"
            SELECT ts.TeacherSpaceId, ts.OwnerPersonId, ts.Name, ts.Status, ts.CreatedAt, ts.UpdatedAt,
                   ts.Description, p.FullName AS OwnerFullName
            FROM dbo.TeacherSpaces ts
            INNER JOIN dbo.People p ON p.PersonId = ts.OwnerPersonId
            WHERE @Search IS NULL OR ts.Name LIKE N'%' + @Search + N'%'
               OR p.FullName LIKE N'%' + @Search + N'%'
               OR TRY_CONVERT(BIGINT, @Search) = ts.TeacherSpaceId
               OR TRY_CONVERT(BIGINT, @Search) = ts.OwnerPersonId
            ORDER BY ts.TeacherSpaceId
            OFFSET @Offset ROWS FETCH NEXT @PageSize ROWS ONLY;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        int totalCount;
        await using (SqlCommand countCommand = new SqlCommand(countSql, connection))
        {
            AddParameter(countCommand, "@Search", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), size: 200);

            object? countResult = await countCommand.ExecuteScalarAsync(cancellationToken);
            totalCount = countResult is null || countResult == DBNull.Value ? 0 : Convert.ToInt32(countResult);
        }

        List<TeacherSpace> items = new List<TeacherSpace>();
        await using (SqlCommand command = new SqlCommand(pageSql, connection))
        {
        AddParameter(command, "@Offset", SqlDbType.Int, offset);
        AddParameter(command, "@PageSize", SqlDbType.Int, pageSize);
        AddParameter(command, "@Search", SqlDbType.NVarChar, string.IsNullOrWhiteSpace(search) ? null : search.Trim(), size: 200);
            await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
            while (await reader.ReadAsync(cancellationToken))
            {
                items.Add(MapTeacherSpace(reader));
            }
        }

        return (items, totalCount);
    }

    public static async Task<List<TeacherSpaceSummary>> BrowseActiveAsync(
        DatabaseConnectionFactory connectionFactory,
        string? search,
        string? subject = null,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT ts.TeacherSpaceId, ts.Name, ts.OwnerPersonId, p.FullName AS TeacherName, ts.Status,
                   ts.Description,
                   CASE WHEN ts.TeacherImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasTeacherImage,
                   COALESCE(rating.AverageRating, CAST(0 AS DECIMAL(3,2))) AS AverageRating,
                   COALESCE(rating.RatingCount, 0) AS RatingCount,
                   tp.SubjectName
            FROM dbo.TeacherSpaces ts
            INNER JOIN dbo.People p ON p.PersonId = ts.OwnerPersonId
            LEFT JOIN dbo.TeacherProfiles tp ON tp.PersonId = ts.OwnerPersonId
            OUTER APPLY
            (
                SELECT CAST(AVG(CAST(r.Rating AS DECIMAL(4,2))) AS DECIMAL(3,2)) AS AverageRating,
                       COUNT(*) AS RatingCount
                FROM dbo.TeacherSpaceRatings r
                WHERE r.TeacherSpaceId = ts.TeacherSpaceId
            ) rating
            WHERE ts.Status = N'Active'
              AND (@Search IS NULL OR ts.Name LIKE N'%' + @Search + N'%' OR p.FullName LIKE N'%' + @Search + N'%'
                   OR TRY_CONVERT(BIGINT, @Search) = ts.TeacherSpaceId
                   OR TRY_CONVERT(BIGINT, @Search) = ts.OwnerPersonId)
              AND (@Subject IS NULL OR tp.SubjectName = @Subject)
            ORDER BY ts.Name, ts.TeacherSpaceId;";

        string? cleanSearch = string.IsNullOrWhiteSpace(search) ? null : search.Trim();
        string? cleanSubject = string.IsNullOrWhiteSpace(subject) ? null : subject.Trim();

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Search", SqlDbType.NVarChar, cleanSearch, 200);
        AddParameter(command, "@Subject", SqlDbType.NVarChar, cleanSubject, 100);

        List<TeacherSpaceSummary> items = new List<TeacherSpaceSummary>();
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new TeacherSpaceSummary
            {
                TeacherSpaceId = reader.GetInt64(0),
                Name = reader.GetString(1),
                TeacherPersonId = reader.GetInt64(2),
                TeacherName = reader.GetString(3),
                Status = reader.GetString(4),
                Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                HasTeacherImage = reader.GetBoolean(6),
                AverageRating = reader.GetDecimal(7),
                RatingCount = reader.GetInt32(8),
                SubjectName = reader.IsDBNull(9) ? null : reader.GetString(9),
            });
        }

        return items;
    }

    public static async Task<List<TeacherSpaceSummary>> GetJoinedByStudentAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT ts.TeacherSpaceId, ts.Name, ts.OwnerPersonId, p.FullName AS TeacherName, ts.Status,
                   ts.Description,
                   CASE WHEN ts.TeacherImageData IS NOT NULL THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS HasTeacherImage,
                   COALESCE(rating.AverageRating, CAST(0 AS DECIMAL(3,2))) AS AverageRating,
                   COALESCE(rating.RatingCount, 0) AS RatingCount,
                   tp.SubjectName
            FROM dbo.SpaceMembers sm
            INNER JOIN dbo.TeacherSpaces ts ON ts.TeacherSpaceId = sm.TeacherSpaceId
            INNER JOIN dbo.People p ON p.PersonId = ts.OwnerPersonId
            LEFT JOIN dbo.TeacherProfiles tp ON tp.PersonId = ts.OwnerPersonId
            OUTER APPLY
            (
                SELECT CAST(AVG(CAST(r.Rating AS DECIMAL(4,2))) AS DECIMAL(3,2)) AS AverageRating,
                       COUNT(*) AS RatingCount
                FROM dbo.TeacherSpaceRatings r
                WHERE r.TeacherSpaceId = ts.TeacherSpaceId
            ) rating
            WHERE sm.PersonId = @StudentPersonId
              AND sm.Status = N'Active'
              AND ts.Status = N'Active'
            ORDER BY ts.Name, ts.TeacherSpaceId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, studentPersonId);

        List<TeacherSpaceSummary> items = new List<TeacherSpaceSummary>();
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new TeacherSpaceSummary
            {
                TeacherSpaceId = reader.GetInt64(0),
                Name = reader.GetString(1),
                TeacherPersonId = reader.GetInt64(2),
                TeacherName = reader.GetString(3),
                Status = reader.GetString(4),
                Description = reader.IsDBNull(5) ? null : reader.GetString(5),
                HasTeacherImage = reader.GetBoolean(6),
                AverageRating = reader.GetDecimal(7),
                RatingCount = reader.GetInt32(8),
                SubjectName = reader.IsDBNull(9) ? null : reader.GetString(9),
            });
        }

        return items;
    }

    public static async Task<bool> UpdateTeacherImageAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        byte[] imageData,
        string imageContentType,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.TeacherSpaces
            SET TeacherImageData = @ImageData,
                TeacherImageContentType = @ImageContentType,
                UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherSpaceId = @TeacherSpaceId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        SqlParameter imageParam = command.Parameters.Add("@ImageData", SqlDbType.VarBinary, -1);
        imageParam.Value = imageData;
        AddParameter(command, "@ImageContentType", SqlDbType.NVarChar, imageContentType, 100);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    }

    public static async Task<bool> UpdateDescriptionAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string? description,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            UPDATE dbo.TeacherSpaces
            SET Description = @Description,
                UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherSpaceId = @TeacherSpaceId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@Description", SqlDbType.NVarChar, description, size: 2000);
        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    }

    public static async Task<(byte[] Data, string ContentType)?> GetTeacherImageAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherImageData, TeacherImageContentType
            FROM dbo.TeacherSpaces
            WHERE TeacherSpaceId = @TeacherSpaceId
              AND TeacherImageData IS NOT NULL
              AND TeacherImageContentType IS NOT NULL;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return ((byte[])reader.GetValue(0), reader.GetString(1));
    }

    private static TeacherSpace MapTeacherSpace(SqlDataReader reader)
    {
        return new TeacherSpace
        {
            TeacherSpaceId = reader.GetInt64(0),
            OwnerPersonId = reader.GetInt64(1),
            Name = reader.GetString(2),
            Status = reader.GetString(3),
            CreatedAt = reader.GetDateTime(4),
            UpdatedAt = reader.GetDateTime(5),
            Description = reader.FieldCount > 6 && !reader.IsDBNull(6) ? reader.GetString(6) : null,
            OwnerFullName = reader.FieldCount > 7 && !reader.IsDBNull(7) ? reader.GetString(7) : null,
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

/// <summary>
/// Publicly browsable summary of an active TeacherSpace (no private teacher contact data).
/// </summary>
public class TeacherSpaceSummary
{
    public long TeacherSpaceId { get; set; }

    public long TeacherPersonId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string TeacherName { get; set; } = string.Empty;

    public string? SubjectName { get; set; }

    public string? Description { get; set; }

    public decimal AverageRating { get; set; }

    public int RatingCount { get; set; }

    public string Status { get; set; } = string.Empty;

    public bool HasTeacherImage { get; set; }
}
