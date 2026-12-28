using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CourseCommissionStudents and provides ADO.NET operations for the table.
/// </summary>
public class CourseCommissionStudent
{
    public long CourseCommissionStudentId { get; set; }

    public long? CourseId { get; set; }

    public long CourseIdSnapshot { get; set; }

    public string CourseTitleSnapshot { get; set; } = string.Empty;

    public long StudentPersonId { get; set; }

    public string StudentNameSnapshot { get; set; } = string.Empty;

    public string StudentPhoneSnapshot { get; set; } = string.Empty;

    public long? FirstCourseEnrollmentId { get; set; }

    public long FirstCourseEnrollmentIdSnapshot { get; set; }

    public DateTime FirstEnrolledAt { get; set; }

    public long? CourseCommissionSettingId { get; set; }

    public string CommissionTypeSnapshot { get; set; } = string.Empty;

    public decimal CommissionValueSnapshot { get; set; }

    public decimal OriginalCoursePriceSnapshot { get; set; }

    public decimal CommissionAmountSnapshot { get; set; }

    public long? MonthlyCourseDueId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CourseCommissionStudents ordered by primary key.
    /// </summary>
    public static async Task<List<CourseCommissionStudent>> GetAllAsync(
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
    public static async Task<List<CourseCommissionStudent>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<CourseCommissionStudent>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            ORDER BY CourseCommissionStudentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<CourseCommissionStudent> items = new List<CourseCommissionStudent>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseCommissionStudent(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<CourseCommissionStudent?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseCommissionStudentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, courseCommissionStudentId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<CourseCommissionStudent?> GetByIdAsync(
        DatabaseTransaction transaction,
        long courseCommissionStudentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, courseCommissionStudentId, cancellationToken);
    }

    private static async Task<CourseCommissionStudent?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseCommissionStudentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            WHERE CourseCommissionStudentId = @CourseCommissionStudentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseCommissionStudentId", SqlDbType.BigInt, courseCommissionStudentId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseCommissionStudent(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseCommissionStudents and returns the generated CourseCommissionStudentId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        CourseCommissionStudent entity, CancellationToken cancellationToken = default)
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
        CourseCommissionStudent entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseCommissionStudent entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseCommissionStudents (CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId)
            OUTPUT INSERTED.CourseCommissionStudentId
            VALUES (@CourseId, @CourseIdSnapshot, @CourseTitleSnapshot, @StudentPersonId, @StudentNameSnapshot, @StudentPhoneSnapshot, @FirstCourseEnrollmentId, @FirstCourseEnrollmentIdSnapshot, @FirstEnrolledAt, @CourseCommissionSettingId, @CommissionTypeSnapshot, @CommissionValueSnapshot, @OriginalCoursePriceSnapshot, @CommissionAmountSnapshot, @MonthlyCourseDueId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@StudentNameSnapshot", SqlDbType.NVarChar, entity.StudentNameSnapshot, size: 200);
        AddParameter(command, "@StudentPhoneSnapshot", SqlDbType.NVarChar, entity.StudentPhoneSnapshot, size: 32);
        AddParameter(command, "@FirstCourseEnrollmentId", SqlDbType.BigInt, entity.FirstCourseEnrollmentId);
        AddParameter(command, "@FirstCourseEnrollmentIdSnapshot", SqlDbType.BigInt, entity.FirstCourseEnrollmentIdSnapshot);
        AddParameter(command, "@FirstEnrolledAt", SqlDbType.DateTime2, entity.FirstEnrolledAt);
        AddParameter(command, "@CourseCommissionSettingId", SqlDbType.BigInt, entity.CourseCommissionSettingId);
        AddParameter(command, "@CommissionTypeSnapshot", SqlDbType.NVarChar, entity.CommissionTypeSnapshot, size: 20);
        AddParameter(command, "@CommissionValueSnapshot", SqlDbType.Decimal, entity.CommissionValueSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@OriginalCoursePriceSnapshot", SqlDbType.Decimal, entity.OriginalCoursePriceSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@CommissionAmountSnapshot", SqlDbType.Decimal, entity.CommissionAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, entity.MonthlyCourseDueId);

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
        CourseCommissionStudent entity, CancellationToken cancellationToken = default)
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
        CourseCommissionStudent entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CourseCommissionStudent entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CourseCommissionStudents
            SET CourseId = @CourseId,
            CourseIdSnapshot = @CourseIdSnapshot,
            CourseTitleSnapshot = @CourseTitleSnapshot,
            StudentPersonId = @StudentPersonId,
            StudentNameSnapshot = @StudentNameSnapshot,
            StudentPhoneSnapshot = @StudentPhoneSnapshot,
            FirstCourseEnrollmentId = @FirstCourseEnrollmentId,
            FirstCourseEnrollmentIdSnapshot = @FirstCourseEnrollmentIdSnapshot,
            FirstEnrolledAt = @FirstEnrolledAt,
            CourseCommissionSettingId = @CourseCommissionSettingId,
            CommissionTypeSnapshot = @CommissionTypeSnapshot,
            CommissionValueSnapshot = @CommissionValueSnapshot,
            OriginalCoursePriceSnapshot = @OriginalCoursePriceSnapshot,
            CommissionAmountSnapshot = @CommissionAmountSnapshot,
            MonthlyCourseDueId = @MonthlyCourseDueId
            WHERE CourseCommissionStudentId = @CourseCommissionStudentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@StudentNameSnapshot", SqlDbType.NVarChar, entity.StudentNameSnapshot, size: 200);
        AddParameter(command, "@StudentPhoneSnapshot", SqlDbType.NVarChar, entity.StudentPhoneSnapshot, size: 32);
        AddParameter(command, "@FirstCourseEnrollmentId", SqlDbType.BigInt, entity.FirstCourseEnrollmentId);
        AddParameter(command, "@FirstCourseEnrollmentIdSnapshot", SqlDbType.BigInt, entity.FirstCourseEnrollmentIdSnapshot);
        AddParameter(command, "@FirstEnrolledAt", SqlDbType.DateTime2, entity.FirstEnrolledAt);
        AddParameter(command, "@CourseCommissionSettingId", SqlDbType.BigInt, entity.CourseCommissionSettingId);
        AddParameter(command, "@CommissionTypeSnapshot", SqlDbType.NVarChar, entity.CommissionTypeSnapshot, size: 20);
        AddParameter(command, "@CommissionValueSnapshot", SqlDbType.Decimal, entity.CommissionValueSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@OriginalCoursePriceSnapshot", SqlDbType.Decimal, entity.OriginalCoursePriceSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@CommissionAmountSnapshot", SqlDbType.Decimal, entity.CommissionAmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, entity.MonthlyCourseDueId);
        AddParameter(command, "@CourseCommissionStudentId", SqlDbType.BigInt, entity.CourseCommissionStudentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseCommissionStudentId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, courseCommissionStudentId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long courseCommissionStudentId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, courseCommissionStudentId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long courseCommissionStudentId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.CourseCommissionStudents
            WHERE CourseCommissionStudentId = @CourseCommissionStudentId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CourseCommissionStudentId", SqlDbType.BigInt, courseCommissionStudentId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Returns unbilled first-enrollment commission rows for a TeacherSpace and month.
    /// </summary>
    public static async Task<List<CourseCommissionStudent>> GetUnbilledForTeacherSpaceInPeriodAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        DateTime periodStart,
        DateTime periodEndExclusive,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            WHERE MonthlyCourseDueId IS NULL AND FirstEnrolledAt >= @PeriodStart AND FirstEnrolledAt < @PeriodEndExclusive AND CourseIdSnapshot IN (SELECT CourseId FROM dbo.Courses WHERE TeacherSpaceId = @TeacherSpaceId)
            ORDER BY CourseCommissionStudentId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@PeriodStart", SqlDbType.DateTime2, periodStart);
        AddParameter(command, "@PeriodEndExclusive", SqlDbType.DateTime2, periodEndExclusive);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseCommissionStudent> items = new List<CourseCommissionStudent>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseCommissionStudent(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns unbilled first-enrollment commission rows for a TeacherSpace and month.
    /// </summary>
    public static async Task<List<CourseCommissionStudent>> GetUnbilledForTeacherSpaceInPeriodAsync(
        DatabaseTransaction transaction,
        long teacherSpaceId,
        DateTime periodStart,
        DateTime periodEndExclusive,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            WHERE MonthlyCourseDueId IS NULL AND FirstEnrolledAt >= @PeriodStart AND FirstEnrolledAt < @PeriodEndExclusive AND CourseIdSnapshot IN (SELECT CourseId FROM dbo.Courses WHERE TeacherSpaceId = @TeacherSpaceId)
            ORDER BY CourseCommissionStudentId;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);
        AddParameter(command, "@PeriodStart", SqlDbType.DateTime2, periodStart);
        AddParameter(command, "@PeriodEndExclusive", SqlDbType.DateTime2, periodEndExclusive);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<CourseCommissionStudent> items = new List<CourseCommissionStudent>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapCourseCommissionStudent(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row using the GetByCourseAndStudent lookup, or null when no row exists.
    /// </summary>
    public static async Task<CourseCommissionStudent?> GetByCourseAndStudentAsync(
        DatabaseConnectionFactory connectionFactory,
        long courseId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            WHERE CourseIdSnapshot = @CourseId AND StudentPersonId = @StudentPersonId
            ORDER BY CourseCommissionStudentId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, studentPersonId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseCommissionStudent(reader);
    }

    /// <summary>
    /// Runs GetByCourseAndStudent inside an existing database transaction.
    /// </summary>
    public static async Task<CourseCommissionStudent?> GetByCourseAndStudentAsync(
        DatabaseTransaction transaction,
        long courseId,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            WHERE CourseIdSnapshot = @CourseId AND StudentPersonId = @StudentPersonId
            ORDER BY CourseCommissionStudentId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, courseId);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, studentPersonId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapCourseCommissionStudent(reader);
    }

    private static CourseCommissionStudent MapCourseCommissionStudent(SqlDataReader reader)
    {
        return new CourseCommissionStudent
        {
            CourseCommissionStudentId = reader.GetInt64(0),
            CourseId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            CourseIdSnapshot = reader.GetInt64(2),
            CourseTitleSnapshot = reader.GetString(3),
            StudentPersonId = reader.GetInt64(4),
            StudentNameSnapshot = reader.GetString(5),
            StudentPhoneSnapshot = reader.GetString(6),
            FirstCourseEnrollmentId = reader.IsDBNull(7) ? null : reader.GetInt64(7),
            FirstCourseEnrollmentIdSnapshot = reader.GetInt64(8),
            FirstEnrolledAt = reader.GetDateTime(9),
            CourseCommissionSettingId = reader.IsDBNull(10) ? null : reader.GetInt64(10),
            CommissionTypeSnapshot = reader.GetString(11),
            CommissionValueSnapshot = reader.GetDecimal(12),
            OriginalCoursePriceSnapshot = reader.GetDecimal(13),
            CommissionAmountSnapshot = reader.GetDecimal(14),
            MonthlyCourseDueId = reader.IsDBNull(15) ? null : reader.GetInt64(15),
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
