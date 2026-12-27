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

    public string Name { get; set; } = string.Empty;

    public string Status { get; set; } = "Active";

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherSpaces ordered by primary key.
    /// </summary>
    public static List<TeacherSpace> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT TeacherSpaceId, OwnerPersonId, Name, Status, CreatedAt, UpdatedAt
            FROM dbo.TeacherSpaces
            ORDER BY TeacherSpaceId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherSpace> items = new List<TeacherSpace>();
        while (reader.Read())
        {
            items.Add(MapTeacherSpace(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherSpace? GetById(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        const string sql = @"
            SELECT TeacherSpaceId, OwnerPersonId, Name, Status, CreatedAt, UpdatedAt
            FROM dbo.TeacherSpaces
            WHERE TeacherSpaceId = @TeacherSpaceId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherSpace(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSpaces and returns the generated TeacherSpaceId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, TeacherSpace entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSpaces (OwnerPersonId, Name, Status)
            OUTPUT INSERTED.TeacherSpaceId
            VALUES (@OwnerPersonId, @Name, @Status);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@OwnerPersonId", SqlDbType.BigInt, entity.OwnerPersonId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 200);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, TeacherSpace entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherSpaces
            SET OwnerPersonId = @OwnerPersonId,
            Name = @Name,
            Status = @Status,
            UpdatedAt = SYSUTCDATETIME()
            WHERE TeacherSpaceId = @TeacherSpaceId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@OwnerPersonId", SqlDbType.BigInt, entity.OwnerPersonId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 200);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long teacherSpaceId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSpaces
            WHERE TeacherSpaceId = @TeacherSpaceId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        return command.ExecuteNonQuery() > 0;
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
