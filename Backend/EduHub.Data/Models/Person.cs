using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.People and provides ADO.NET operations for the People table.
/// </summary>
public class Person
{
    public long PersonId { get; set; }

    public string FullName { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public string? Email { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime UpdatedAt { get; set; }

    /// <summary>
    /// Inserts a new row into dbo.People and returns the generated PersonId.
    /// </summary>
    public static long Insert(
        DatabaseConnectionFactory connectionFactory,
        string fullName,
        string phone,
        string? email)
    {
        if (string.IsNullOrWhiteSpace(fullName))
        {
            throw new ArgumentException("Full name is required.", nameof(fullName));
        }

        if (string.IsNullOrWhiteSpace(phone))
        {
            throw new ArgumentException("Phone is required.", nameof(phone));
        }

        const string sql = @"
            INSERT INTO dbo.People (FullName, Phone, Email)
            OUTPUT INSERTED.PersonId
            VALUES (@FullName, @Phone, @Email);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 200).Value = fullName;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 32).Value = phone;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 320).Value = (object?)email ?? DBNull.Value;

        object? result = command.ExecuteScalar();
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the person did not return a PersonId.");
        }

        return Convert.ToInt64(result);
    }

    /// <summary>
    /// Returns one person by PersonId, or null when no row exists.
    /// </summary>
    public static Person? GetById(DatabaseConnectionFactory connectionFactory, long personId)
    {
        const string sql = @"
            SELECT PersonId, FullName, Phone, Email, CreatedAt, UpdatedAt
            FROM dbo.People
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapPerson(reader);
    }

    /// <summary>
    /// Returns all people ordered by PersonId.
    /// </summary>
    public static List<Person> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT PersonId, FullName, Phone, Email, CreatedAt, UpdatedAt
            FROM dbo.People
            ORDER BY PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Person> people = new List<Person>();
        while (reader.Read())
        {
            people.Add(MapPerson(reader));
        }

        return people;
    }

    /// <summary>
    /// Updates the name, phone, and email of an existing person.
    /// Returns true when a row was updated, or false when the PersonId was not found.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, Person person)
    {
        ArgumentNullException.ThrowIfNull(person);

        if (string.IsNullOrWhiteSpace(person.FullName))
        {
            throw new ArgumentException("Full name is required.", nameof(person));
        }

        if (string.IsNullOrWhiteSpace(person.Phone))
        {
            throw new ArgumentException("Phone is required.", nameof(person));
        }

        const string sql = @"
            UPDATE dbo.People
            SET FullName = @FullName,
                Phone = @Phone,
                Email = @Email,
                UpdatedAt = SYSUTCDATETIME()
            WHERE PersonId = @PersonId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = person.PersonId;
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 200).Value = person.FullName;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 32).Value = person.Phone;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 320).Value = (object?)person.Email ?? DBNull.Value;

        return command.ExecuteNonQuery() > 0;
    }

    private static Person MapPerson(SqlDataReader reader)
    {
        return new Person
        {
            PersonId = reader.GetInt64(0),
            FullName = reader.GetString(1),
            Phone = reader.GetString(2),
            Email = reader.IsDBNull(3) ? null : reader.GetString(3),
            CreatedAt = reader.GetDateTime(4),
            UpdatedAt = reader.GetDateTime(5)
        };
    }
}
