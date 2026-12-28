using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.StudyYears and provides ADO.NET operations for the table.
/// </summary>
public class StudyYear
{
    public byte StudyYearId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Stage { get; set; } = string.Empty;

    public byte SequenceNo { get; set; }

    public byte? NextStudyYearId { get; set; }

    /// <summary>
    /// Returns all rows from dbo.StudyYears ordered by primary key.
    /// </summary>
    public static async Task<List<StudyYear>> GetAllAsync(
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
    public static async Task<List<StudyYear>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<StudyYear>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudyYearId, Name, Stage, SequenceNo, NextStudyYearId
            FROM dbo.StudyYears
            ORDER BY StudyYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<StudyYear> items = new List<StudyYear>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudyYear(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<StudyYear?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        byte studyYearId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, studyYearId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<StudyYear?> GetByIdAsync(
        DatabaseTransaction transaction,
        byte studyYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, studyYearId, cancellationToken);
    }

    private static async Task<StudyYear?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        byte studyYearId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudyYearId, Name, Stage, SequenceNo, NextStudyYearId
            FROM dbo.StudyYears
            WHERE StudyYearId = @StudyYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapStudyYear(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.StudyYears.
    /// </summary>
    public static async Task<bool> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        StudyYear entity, CancellationToken cancellationToken = default)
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
        StudyYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudyYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudyYears (StudyYearId, Name, Stage, SequenceNo, NextStudyYearId)
            VALUES (@StudyYearId, @Name, @Stage, @SequenceNo, @NextStudyYearId);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, entity.StudyYearId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@Stage", SqlDbType.NVarChar, entity.Stage, size: 20);
        AddParameter(command, "@SequenceNo", SqlDbType.TinyInt, entity.SequenceNo);
        AddParameter(command, "@NextStudyYearId", SqlDbType.TinyInt, entity.NextStudyYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        StudyYear entity, CancellationToken cancellationToken = default)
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
        StudyYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudyYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudyYears
            SET Name = @Name,
            Stage = @Stage,
            SequenceNo = @SequenceNo,
            NextStudyYearId = @NextStudyYearId
            WHERE StudyYearId = @StudyYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@Stage", SqlDbType.NVarChar, entity.Stage, size: 20);
        AddParameter(command, "@SequenceNo", SqlDbType.TinyInt, entity.SequenceNo);
        AddParameter(command, "@NextStudyYearId", SqlDbType.TinyInt, entity.NextStudyYearId);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, entity.StudyYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        byte studyYearId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, studyYearId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        byte studyYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, studyYearId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        byte studyYearId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.StudyYears
            WHERE StudyYearId = @StudyYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudyYearId", SqlDbType.TinyInt, studyYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    private static StudyYear MapStudyYear(SqlDataReader reader)
    {
        return new StudyYear
        {
            StudyYearId = reader.GetByte(0),
            Name = reader.GetString(1),
            Stage = reader.GetString(2),
            SequenceNo = reader.GetByte(3),
            NextStudyYearId = reader.IsDBNull(4) ? null : reader.GetByte(4),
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
