using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherProfiles and provides ADO.NET operations for the table.
/// </summary>
public class TeacherProfile
{
    public long PersonId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherProfiles ordered by primary key.
    /// </summary>
    public static List<TeacherProfile> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT PersonId
            FROM dbo.TeacherProfiles
            ORDER BY PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherProfile> items = new List<TeacherProfile>();
        while (reader.Read())
        {
            items.Add(MapTeacherProfile(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherProfile? GetById(DatabaseConnectionFactory connectionFactory, long personId)
    {
        const string sql = @"
            SELECT PersonId
            FROM dbo.TeacherProfiles
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherProfile(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherProfiles.
    /// </summary>
    public static bool Insert(DatabaseConnectionFactory connectionFactory, TeacherProfile entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherProfiles (PersonId)
            VALUES (@PersonId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long personId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherProfiles
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        return command.ExecuteNonQuery() > 0;
    }

    private static TeacherProfile MapTeacherProfile(SqlDataReader reader)
    {
        return new TeacherProfile
        {
            PersonId = reader.GetInt64(0),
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
