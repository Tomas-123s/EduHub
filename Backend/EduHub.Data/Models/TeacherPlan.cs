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

    public int? MaxStudents { get; set; }

    public int? MaxVideos { get; set; }

    public decimal? MaxStorageGB { get; set; }

    public int? MaxCourses { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherPlans ordered by primary key.
    /// </summary>
    public static List<TeacherPlan> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT TeacherPlanId, Name, Price, DurationDays, MaxStudents, MaxVideos, MaxStorageGB, MaxCourses, IsActive, CreatedAt
            FROM dbo.TeacherPlans
            ORDER BY TeacherPlanId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherPlan> items = new List<TeacherPlan>();
        while (reader.Read())
        {
            items.Add(MapTeacherPlan(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherPlan? GetById(DatabaseConnectionFactory connectionFactory, long teacherPlanId)
    {
        const string sql = @"
            SELECT TeacherPlanId, Name, Price, DurationDays, MaxStudents, MaxVideos, MaxStorageGB, MaxCourses, IsActive, CreatedAt
            FROM dbo.TeacherPlans
            WHERE TeacherPlanId = @TeacherPlanId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, teacherPlanId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherPlan(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherPlans and returns the generated TeacherPlanId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, TeacherPlan entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherPlans (Name, Price, DurationDays, MaxStudents, MaxVideos, MaxStorageGB, MaxCourses, IsActive)
            OUTPUT INSERTED.TeacherPlanId
            VALUES (@Name, @Price, @DurationDays, @MaxStudents, @MaxVideos, @MaxStorageGB, @MaxCourses, @IsActive);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Price", SqlDbType.Decimal, entity.Price, precision: 12, scale: 2);
        AddParameter(command, "@DurationDays", SqlDbType.SmallInt, entity.DurationDays);
        AddParameter(command, "@MaxStudents", SqlDbType.Int, entity.MaxStudents);
        AddParameter(command, "@MaxVideos", SqlDbType.Int, entity.MaxVideos);
        AddParameter(command, "@MaxStorageGB", SqlDbType.Decimal, entity.MaxStorageGB, precision: 12, scale: 2);
        AddParameter(command, "@MaxCourses", SqlDbType.Int, entity.MaxCourses);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, TeacherPlan entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherPlans
            SET Name = @Name,
            Price = @Price,
            DurationDays = @DurationDays,
            MaxStudents = @MaxStudents,
            MaxVideos = @MaxVideos,
            MaxStorageGB = @MaxStorageGB,
            MaxCourses = @MaxCourses,
            IsActive = @IsActive
            WHERE TeacherPlanId = @TeacherPlanId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 100);
        AddParameter(command, "@Price", SqlDbType.Decimal, entity.Price, precision: 12, scale: 2);
        AddParameter(command, "@DurationDays", SqlDbType.SmallInt, entity.DurationDays);
        AddParameter(command, "@MaxStudents", SqlDbType.Int, entity.MaxStudents);
        AddParameter(command, "@MaxVideos", SqlDbType.Int, entity.MaxVideos);
        AddParameter(command, "@MaxStorageGB", SqlDbType.Decimal, entity.MaxStorageGB, precision: 12, scale: 2);
        AddParameter(command, "@MaxCourses", SqlDbType.Int, entity.MaxCourses);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, entity.TeacherPlanId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long teacherPlanId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherPlans
            WHERE TeacherPlanId = @TeacherPlanId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, teacherPlanId);

        return command.ExecuteNonQuery() > 0;
    }

    private static TeacherPlan MapTeacherPlan(SqlDataReader reader)
    {
        return new TeacherPlan
        {
            TeacherPlanId = reader.GetInt64(0),
            Name = reader.GetString(1),
            Price = reader.GetDecimal(2),
            DurationDays = reader.GetInt16(3),
            MaxStudents = reader.IsDBNull(4) ? null : reader.GetInt32(4),
            MaxVideos = reader.IsDBNull(5) ? null : reader.GetInt32(5),
            MaxStorageGB = reader.IsDBNull(6) ? null : reader.GetDecimal(6),
            MaxCourses = reader.IsDBNull(7) ? null : reader.GetInt32(7),
            IsActive = reader.GetBoolean(8),
            CreatedAt = reader.GetDateTime(9),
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
