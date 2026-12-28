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
    public static async Task<List<StudentProfile>> GetAllAsync(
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
    public static async Task<List<StudentProfile>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<StudentProfile>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PersonId, CurrentStudyYearId
            FROM dbo.StudentProfiles
            ORDER BY PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<StudentProfile> items = new List<StudentProfile>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentProfile(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<StudentProfile?> GetByIdAsync(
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
    public static async Task<StudentProfile?> GetByIdAsync(
        DatabaseTransaction transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, personId, cancellationToken);
    }

    private static async Task<StudentProfile?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long personId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT PersonId, CurrentStudyYearId
            FROM dbo.StudentProfiles
            WHERE PersonId = @PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapStudentProfile(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.StudentProfiles.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        StudentProfile entity, CancellationToken cancellationToken = default)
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
        StudentProfile entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudentProfile entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudentProfiles (PersonId, CurrentStudyYearId)
            VALUES (@PersonId, @CurrentStudyYearId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, entity.PersonId);
        AddParameter(command, "@CurrentStudyYearId", SqlDbType.TinyInt, entity.CurrentStudyYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        StudentProfile entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await UpdateCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Update inside an existing database transaction.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseTransaction transaction,
        StudentProfile entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudentProfile entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudentProfiles
            SET CurrentStudyYearId = @CurrentStudyYearId
            WHERE PersonId = @PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@CurrentStudyYearId", SqlDbType.TinyInt, entity.CurrentStudyYearId);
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
            DELETE FROM dbo.StudentProfiles
            WHERE PersonId = @PersonId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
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
