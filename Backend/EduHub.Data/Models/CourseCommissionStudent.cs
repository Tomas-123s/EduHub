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
    public static List<CourseCommissionStudent> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            ORDER BY CourseCommissionStudentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<CourseCommissionStudent> items = new List<CourseCommissionStudent>();
        while (reader.Read())
        {
            items.Add(MapCourseCommissionStudent(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static CourseCommissionStudent? GetById(DatabaseConnectionFactory connectionFactory, long courseCommissionStudentId)
    {
        const string sql = @"
            SELECT CourseCommissionStudentId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId
            FROM dbo.CourseCommissionStudents
            WHERE CourseCommissionStudentId = @CourseCommissionStudentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseCommissionStudentId", SqlDbType.BigInt, courseCommissionStudentId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCourseCommissionStudent(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.CourseCommissionStudents and returns the generated CourseCommissionStudentId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, CourseCommissionStudent entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CourseCommissionStudents (CourseId, CourseIdSnapshot, CourseTitleSnapshot, StudentPersonId, StudentNameSnapshot, StudentPhoneSnapshot, FirstCourseEnrollmentId, FirstCourseEnrollmentIdSnapshot, FirstEnrolledAt, CourseCommissionSettingId, CommissionTypeSnapshot, CommissionValueSnapshot, OriginalCoursePriceSnapshot, CommissionAmountSnapshot, MonthlyCourseDueId)
            OUTPUT INSERTED.CourseCommissionStudentId
            VALUES (@CourseId, @CourseIdSnapshot, @CourseTitleSnapshot, @StudentPersonId, @StudentNameSnapshot, @StudentPhoneSnapshot, @FirstCourseEnrollmentId, @FirstCourseEnrollmentIdSnapshot, @FirstEnrolledAt, @CourseCommissionSettingId, @CommissionTypeSnapshot, @CommissionValueSnapshot, @OriginalCoursePriceSnapshot, @CommissionAmountSnapshot, @MonthlyCourseDueId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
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

        object? result = command.ExecuteScalar();
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, CourseCommissionStudent entity)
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

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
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

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long courseCommissionStudentId)
    {
        const string sql = @"
            DELETE FROM dbo.CourseCommissionStudents
            WHERE CourseCommissionStudentId = @CourseCommissionStudentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CourseCommissionStudentId", SqlDbType.BigInt, courseCommissionStudentId);

        return command.ExecuteNonQuery() > 0;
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
