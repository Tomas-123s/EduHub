using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.MonthlyCourseDues and provides ADO.NET operations for the table.
/// </summary>
public class MonthlyCourseDue
{
    public long MonthlyCourseDueId { get; set; }

    public long MonthlyCommissionStatementId { get; set; }

    public long? CourseId { get; set; }

    public long CourseIdSnapshot { get; set; }

    public string CourseTitleSnapshot { get; set; } = string.Empty;

    public int CountedStudentCount { get; set; } = 0;

    public decimal AmountDue { get; set; } = 0m;

    public DateTime CalculatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.MonthlyCourseDues ordered by primary key.
    /// </summary>
    public static List<MonthlyCourseDue> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT MonthlyCourseDueId, MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue, CalculatedAt
            FROM dbo.MonthlyCourseDues
            ORDER BY MonthlyCourseDueId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<MonthlyCourseDue> items = new List<MonthlyCourseDue>();
        while (reader.Read())
        {
            items.Add(MapMonthlyCourseDue(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static MonthlyCourseDue? GetById(DatabaseConnectionFactory connectionFactory, long monthlyCourseDueId)
    {
        const string sql = @"
            SELECT MonthlyCourseDueId, MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue, CalculatedAt
            FROM dbo.MonthlyCourseDues
            WHERE MonthlyCourseDueId = @MonthlyCourseDueId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, monthlyCourseDueId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapMonthlyCourseDue(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.MonthlyCourseDues and returns the generated MonthlyCourseDueId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, MonthlyCourseDue entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.MonthlyCourseDues (MonthlyCommissionStatementId, CourseId, CourseIdSnapshot, CourseTitleSnapshot, CountedStudentCount, AmountDue)
            OUTPUT INSERTED.MonthlyCourseDueId
            VALUES (@MonthlyCommissionStatementId, @CourseId, @CourseIdSnapshot, @CourseTitleSnapshot, @CountedStudentCount, @AmountDue);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@CountedStudentCount", SqlDbType.Int, entity.CountedStudentCount);
        AddParameter(command, "@AmountDue", SqlDbType.Decimal, entity.AmountDue, precision: 12, scale: 2);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, MonthlyCourseDue entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.MonthlyCourseDues
            SET MonthlyCommissionStatementId = @MonthlyCommissionStatementId,
            CourseId = @CourseId,
            CourseIdSnapshot = @CourseIdSnapshot,
            CourseTitleSnapshot = @CourseTitleSnapshot,
            CountedStudentCount = @CountedStudentCount,
            AmountDue = @AmountDue,
            CalculatedAt = @CalculatedAt
            WHERE MonthlyCourseDueId = @MonthlyCourseDueId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@CourseId", SqlDbType.BigInt, entity.CourseId);
        AddParameter(command, "@CourseIdSnapshot", SqlDbType.BigInt, entity.CourseIdSnapshot);
        AddParameter(command, "@CourseTitleSnapshot", SqlDbType.NVarChar, entity.CourseTitleSnapshot, size: 200);
        AddParameter(command, "@CountedStudentCount", SqlDbType.Int, entity.CountedStudentCount);
        AddParameter(command, "@AmountDue", SqlDbType.Decimal, entity.AmountDue, precision: 12, scale: 2);
        AddParameter(command, "@CalculatedAt", SqlDbType.DateTime2, entity.CalculatedAt);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, entity.MonthlyCourseDueId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long monthlyCourseDueId)
    {
        const string sql = @"
            DELETE FROM dbo.MonthlyCourseDues
            WHERE MonthlyCourseDueId = @MonthlyCourseDueId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCourseDueId", SqlDbType.BigInt, monthlyCourseDueId);

        return command.ExecuteNonQuery() > 0;
    }

    private static MonthlyCourseDue MapMonthlyCourseDue(SqlDataReader reader)
    {
        return new MonthlyCourseDue
        {
            MonthlyCourseDueId = reader.GetInt64(0),
            MonthlyCommissionStatementId = reader.GetInt64(1),
            CourseId = reader.IsDBNull(2) ? null : reader.GetInt64(2),
            CourseIdSnapshot = reader.GetInt64(3),
            CourseTitleSnapshot = reader.GetString(4),
            CountedStudentCount = reader.GetInt32(5),
            AmountDue = reader.GetDecimal(6),
            CalculatedAt = reader.GetDateTime(7),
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
