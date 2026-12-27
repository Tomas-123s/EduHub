using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.StudentProfiles and provides ADO.NET operations for the table.
/// </summary>
public class StudentProfile
{
    public long PersonId { get; set; }

    public byte CurrentStudyYearId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.StudentProfiles ordered by primary key.
    /// </summary>
    public static List<StudentProfile> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT PersonId, CurrentStudyYearId
            FROM dbo.StudentProfiles
            ORDER BY PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<StudentProfile> items = new List<StudentProfile>();
        while (reader.Read())
        {
            items.Add(MapStudentProfile(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static StudentProfile? GetById(DatabaseConnectionFactory connectionFactory, long personId)
    {
        const string sql = @"
            SELECT PersonId, CurrentStudyYearId
            FROM dbo.StudentProfiles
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

        return MapStudentProfile(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.StudentProfiles.
    /// </summary>
    public static bool Insert(DatabaseConnectionFactory connectionFactory, StudentProfile entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudentProfiles (PersonId, CurrentStudyYearId)
            VALUES (@PersonId, @CurrentStudyYearId);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);
        AddParameter(command, "@CurrentStudyYearId", SqlDbType.TinyInt, entity.CurrentStudyYearId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, StudentProfile entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudentProfiles
            SET CurrentStudyYearId = @CurrentStudyYearId
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CurrentStudyYearId", SqlDbType.TinyInt, entity.CurrentStudyYearId);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long personId)
    {
        const string sql = @"
            DELETE FROM dbo.StudentProfiles
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        return command.ExecuteNonQuery() > 0;
    }

    private static StudentProfile MapStudentProfile(SqlDataReader reader)
    {
        return new StudentProfile
        {
            PersonId = reader.GetInt64(0),
            CurrentStudyYearId = reader.GetByte(1),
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
