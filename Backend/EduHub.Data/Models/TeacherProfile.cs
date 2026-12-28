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
    public static async Task<List<TeacherProfile>> GetAllAsync(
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
    public static async Task<List<TeacherProfile>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<TeacherProfile>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PersonId
            FROM dbo.TeacherProfiles
            ORDER BY PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<TeacherProfile> items = new List<TeacherProfile>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapTeacherProfile(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<TeacherProfile?> GetByIdAsync(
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
    public static async Task<TeacherProfile?> GetByIdAsync(
        DatabaseTransaction transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, personId, cancellationToken);
    }

    private static async Task<TeacherProfile?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PersonId
            FROM dbo.TeacherProfiles
            WHERE PersonId = @PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapTeacherProfile(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherProfiles.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherProfile entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseTransaction transaction,
        TeacherProfile entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherProfile entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherProfiles (PersonId)
            VALUES (@PersonId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, personId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, personId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherProfiles
            WHERE PersonId = @PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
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
