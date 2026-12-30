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
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        string fullName, string phone, string? email, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, fullName, phone, email, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        string fullName, string phone, string? email, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, fullName, phone, email, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        string fullName, string phone, string? email, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 200).Value = fullName;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 32).Value = phone;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 320).Value = (object?)email ?? DBNull.Value;

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the person did not return a PersonId.");
        }

        return Convert.ToInt64(result);
    
    }

    /// <summary>
    /// Returns one person by PersonId, or null when no row exists.
    /// </summary>
    public static async Task<Person?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, personId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Person?> GetByIdAsync(
        DatabaseTransaction transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, personId, cancellationToken);
    }

    private static async Task<Person?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PersonId, FullName, Phone, Email, CreatedAt, UpdatedAt
            FROM dbo.People
            WHERE PersonId = @PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapPerson(reader);
    
    }

    /// <summary>
    /// Returns all people ordered by PersonId.
    /// </summary>
    public static async Task<List<Person>> GetAllAsync(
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
    public static async Task<List<Person>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Person>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PersonId, FullName, Phone, Email, CreatedAt, UpdatedAt
            FROM dbo.People
            ORDER BY PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Person> people = new List<Person>();
        while (await reader.ReadAsync(cancellationToken))
        {
            people.Add(MapPerson(reader));
        }

        return people;
    
    }

    /// <summary>
    /// Updates the name, phone, and email of an existing person.
    /// Returns true when a row was updated, or false when the PersonId was not found.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        Person person, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateCoreAsync(connection, null, person, cancellationToken);
    }

    public static async Task<bool> UpdateNameAsync(DatabaseConnectionFactory connectionFactory, long personId, string fullName, CancellationToken cancellationToken = default)
    {
        const string sql = @"UPDATE dbo.People SET FullName = @FullName, UpdatedAt = SYSUTCDATETIME() WHERE PersonId = @PersonId;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = personId;
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 200).Value = fullName;
        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    /// <summary>
    /// Runs Update inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseTransaction transaction,
        Person person, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, person, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Person person, CancellationToken cancellationToken = default)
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


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        command.Parameters.Add("@PersonId", SqlDbType.BigInt).Value = person.PersonId;
        command.Parameters.Add("@FullName", SqlDbType.NVarChar, 200).Value = person.FullName;
        command.Parameters.Add("@Phone", SqlDbType.NVarChar, 32).Value = person.Phone;
        command.Parameters.Add("@Email", SqlDbType.NVarChar, 320).Value = (object?)person.Email ?? DBNull.Value;

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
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
