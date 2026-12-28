using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherPlans and provides ADO.NET operations for the table.
/// </summary>
public class TeacherPlan
{
    public long TeacherPlanId { get; set; }

    public string Name { get; set; } = string.Empty;

    public decimal Price { get; set; }

    public short DurationDays { get; set; }

    public short? DurationMonths { get; set; }

    public int? MaxStudents { get; set; }

    public int? MaxOfflineStudents { get; set; }

    public int? MaxOnlineStudents { get; set; }

    public decimal OnlineStudentFee { get; set; }

    public string OnlineStudentFeeType { get; set; } = "Fixed";

    public int? MaxVideos { get; set; }

    public decimal? MaxStorageGB { get; set; }

    public int? MaxCourses { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherPlans ordered by primary key.
    /// </summary>
    public static async Task<List<TeacherPlan>> GetAllAsync(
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
    public static async Task<List<TeacherPlan>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherPlan>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherPlanId, Name, Price, DurationDays, DurationMonths, MaxStudents, MaxOfflineStudents, MaxOnlineStudents, OnlineStudentFee, OnlineStudentFeeType, MaxVideos, MaxStorageGB, MaxCourses, IsActive, CreatedAt
            FROM dbo.TeacherPlans
            ORDER BY TeacherPlanId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherPlan> items = new List<TeacherPlan>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherPlan(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherPlan?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, teacherPlanId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<TeacherPlan?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherPlanId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, teacherPlanId, cancellationToken);
    }

    private static async Task<TeacherPlan?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherPlanId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT TeacherPlanId, Name, Price, DurationDays, DurationMonths, MaxStudents, MaxOfflineStudents, MaxOnlineStudents, OnlineStudentFee, OnlineStudentFeeType, MaxVideos, MaxStorageGB, MaxCourses, IsActive, CreatedAt
            FROM dbo.TeacherPlans
            WHERE TeacherPlanId = @TeacherPlanId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, teacherPlanId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherPlan(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherPlans and returns the generated TeacherPlanId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherPlan entity, CancellationToken cancellationToken = default)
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
        TeacherPlan entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherPlan entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherPlans (Name, Price, DurationDays, DurationMonths, MaxStudents, MaxOfflineStudents, MaxOnlineStudents, OnlineStudentFee, OnlineStudentFeeType, MaxVideos, MaxStorageGB, MaxCourses, IsActive)
            OUTPUT INSERTED.TeacherPlanId
            VALUES (@Name, @Price, @DurationDays, @DurationMonths, @MaxStudents, @MaxOfflineStudents, @MaxOnlineStudents, @OnlineStudentFee, @OnlineStudentFeeType, @MaxVideos, @MaxStorageGB, @MaxCourses, @IsActive);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Price", SqlDbType.Decimal, entity.Price, precision: 12, scale: 2);
        AddParameter(command, "@DurationDays", SqlDbType.SmallInt, entity.DurationDays);
        AddParameter(command, "@DurationMonths", SqlDbType.SmallInt, entity.DurationMonths);
        AddParameter(command, "@MaxStudents", SqlDbType.Int, entity.MaxStudents);
        AddParameter(command, "@MaxOfflineStudents", SqlDbType.Int, entity.MaxOfflineStudents);
        AddParameter(command, "@MaxOnlineStudents", SqlDbType.Int, entity.MaxOnlineStudents);
        AddParameter(command, "@OnlineStudentFee", SqlDbType.Decimal, entity.OnlineStudentFee, precision: 12, scale: 2);
        AddParameter(command, "@OnlineStudentFeeType", SqlDbType.NVarChar, entity.OnlineStudentFeeType, size: 20);
        AddParameter(command, "@MaxVideos", SqlDbType.Int, entity.MaxVideos);
        AddParameter(command, "@MaxStorageGB", SqlDbType.Decimal, entity.MaxStorageGB, precision: 12, scale: 2);
        AddParameter(command, "@MaxCourses", SqlDbType.Int, entity.MaxCourses);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);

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
        TeacherPlan entity, CancellationToken cancellationToken = default)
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
        TeacherPlan entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherPlan entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherPlans
            SET Name = @Name,
            Price = @Price,
            DurationDays = @DurationDays,
            DurationMonths = @DurationMonths,
            MaxStudents = @MaxStudents,
            MaxOfflineStudents = @MaxOfflineStudents,
            MaxOnlineStudents = @MaxOnlineStudents,
            OnlineStudentFee = @OnlineStudentFee,
            OnlineStudentFeeType = @OnlineStudentFeeType,
            MaxVideos = @MaxVideos,
            MaxStorageGB = @MaxStorageGB,
            MaxCourses = @MaxCourses,
            IsActive = @IsActive
            WHERE TeacherPlanId = @TeacherPlanId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Price", SqlDbType.Decimal, entity.Price, precision: 12, scale: 2);
        AddParameter(command, "@DurationDays", SqlDbType.SmallInt, entity.DurationDays);
        AddParameter(command, "@DurationMonths", SqlDbType.SmallInt, entity.DurationMonths);
        AddParameter(command, "@MaxStudents", SqlDbType.Int, entity.MaxStudents);
        AddParameter(command, "@MaxOfflineStudents", SqlDbType.Int, entity.MaxOfflineStudents);
        AddParameter(command, "@MaxOnlineStudents", SqlDbType.Int, entity.MaxOnlineStudents);
        AddParameter(command, "@OnlineStudentFee", SqlDbType.Decimal, entity.OnlineStudentFee, precision: 12, scale: 2);
        AddParameter(command, "@OnlineStudentFeeType", SqlDbType.NVarChar, entity.OnlineStudentFeeType, size: 20);
        AddParameter(command, "@MaxVideos", SqlDbType.Int, entity.MaxVideos);
        AddParameter(command, "@MaxStorageGB", SqlDbType.Decimal, entity.MaxStorageGB, precision: 12, scale: 2);
        AddParameter(command, "@MaxCourses", SqlDbType.Int, entity.MaxCourses);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, entity.TeacherPlanId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, teacherPlanId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long teacherPlanId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, teacherPlanId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherPlanId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherPlans
            WHERE TeacherPlanId = @TeacherPlanId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, teacherPlanId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    private static TeacherPlan MapTeacherPlan(SqlDataReader reader)
    {
        return new TeacherPlan
        {
            TeacherPlanId = reader.GetInt64(0),
            Name = reader.GetString(1),
            Price = reader.GetDecimal(2),
            DurationDays = reader.GetInt16(3),
            DurationMonths = reader.IsDBNull(4) ? null : reader.GetInt16(4),
            MaxStudents = reader.IsDBNull(5) ? null : reader.GetInt32(5),
            MaxOfflineStudents = reader.IsDBNull(6) ? null : reader.GetInt32(6),
            MaxOnlineStudents = reader.IsDBNull(7) ? null : reader.GetInt32(7),
            OnlineStudentFee = reader.GetDecimal(8),
            OnlineStudentFeeType = reader.GetString(9),
            MaxVideos = reader.IsDBNull(10) ? null : reader.GetInt32(10),
            MaxStorageGB = reader.IsDBNull(11) ? null : reader.GetDecimal(11),
            MaxCourses = reader.IsDBNull(12) ? null : reader.GetInt32(12),
            IsActive = reader.GetBoolean(13),
            CreatedAt = reader.GetDateTime(14),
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
