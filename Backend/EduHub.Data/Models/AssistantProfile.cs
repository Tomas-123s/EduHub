using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AssistantProfiles and provides ADO.NET operations for the table.
/// </summary>
public class AssistantProfile
{
    public long PersonId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.AssistantProfiles ordered by primary key.
    /// </summary>
    public static List<AssistantProfile> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT PersonId
            FROM dbo.AssistantProfiles
            ORDER BY PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<AssistantProfile> items = new List<AssistantProfile>();
        while (reader.Read())
        {
            items.Add(MapAssistantProfile(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static AssistantProfile? GetById(DatabaseConnectionFactory connectionFactory, long personId)
    {
        const string sql = @"
            SELECT PersonId
            FROM dbo.AssistantProfiles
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

        return MapAssistantProfile(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.AssistantProfiles.
    /// </summary>
    public static bool Insert(DatabaseConnectionFactory connectionFactory, AssistantProfile entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AssistantProfiles (PersonId)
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
            DELETE FROM dbo.AssistantProfiles
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        return command.ExecuteNonQuery() > 0;
    }

    private static AssistantProfile MapAssistantProfile(SqlDataReader reader)
    {
        return new AssistantProfile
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
