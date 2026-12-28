using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.StudentStudyYearHistory and provides ADO.NET operations for the table.
/// </summary>
public class StudentStudyYearHistory
{
    public long StudentStudyYearHistoryId { get; set; }

    public long StudentPersonId { get; set; }

    public long AcademicYearId { get; set; }

    public byte? FromStudyYearId { get; set; }

    public byte? ToStudyYearId { get; set; }

    public long QualifyingPreservationRecordId { get; set; }

    public DateTime ChangedAt { get; set; }

    public string ChangeReason { get; set; } = string.Empty;

    /// <summary>
    /// Returns all rows from dbo.StudentStudyYearHistory ordered by primary key.
    /// </summary>
    public static async Task<List<StudentStudyYearHistory>> GetAllAsync(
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
    public static async Task<List<StudentStudyYearHistory>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<StudentStudyYearHistory>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudentStudyYearHistoryId, StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangedAt, ChangeReason
            FROM dbo.StudentStudyYearHistory
            ORDER BY StudentStudyYearHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<StudentStudyYearHistory> items = new List<StudentStudyYearHistory>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentStudyYearHistory(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<StudentStudyYearHistory?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentStudyYearHistoryId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, studentStudyYearHistoryId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<StudentStudyYearHistory?> GetByIdAsync(
        DatabaseTransaction transaction,
        long studentStudyYearHistoryId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, studentStudyYearHistoryId, cancellationToken);
    }

    private static async Task<StudentStudyYearHistory?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long studentStudyYearHistoryId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudentStudyYearHistoryId, StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangedAt, ChangeReason
            FROM dbo.StudentStudyYearHistory
            WHERE StudentStudyYearHistoryId = @StudentStudyYearHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudentStudyYearHistoryId", SqlDbType.BigInt, studentStudyYearHistoryId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapStudentStudyYearHistory(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.StudentStudyYearHistory and returns the generated StudentStudyYearHistoryId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        StudentStudyYearHistory entity, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    /// <summary>
    /// Runs Insert inside an existing database transaction.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        StudentStudyYearHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudentStudyYearHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.StudentStudyYearHistory (StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangeReason)
            OUTPUT INSERTED.StudentStudyYearHistoryId
            VALUES (@StudentPersonId, @AcademicYearId, @FromStudyYearId, @ToStudyYearId, @QualifyingPreservationRecordId, @ChangeReason);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);
        AddParameter(command, "@FromStudyYearId", SqlDbType.TinyInt, entity.FromStudyYearId);
        AddParameter(command, "@ToStudyYearId", SqlDbType.TinyInt, entity.ToStudyYearId);
        AddParameter(command, "@QualifyingPreservationRecordId", SqlDbType.BigInt, entity.QualifyingPreservationRecordId);
        AddParameter(command, "@ChangeReason", SqlDbType.NVarChar, entity.ChangeReason, size: 200);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        StudentStudyYearHistory entity, CancellationToken cancellationToken = default)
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
        StudentStudyYearHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        StudentStudyYearHistory entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.StudentStudyYearHistory
            SET StudentPersonId = @StudentPersonId,
            AcademicYearId = @AcademicYearId,
            FromStudyYearId = @FromStudyYearId,
            ToStudyYearId = @ToStudyYearId,
            QualifyingPreservationRecordId = @QualifyingPreservationRecordId,
            ChangedAt = @ChangedAt,
            ChangeReason = @ChangeReason
            WHERE StudentStudyYearHistoryId = @StudentStudyYearHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudentPersonId", SqlDbType.BigInt, entity.StudentPersonId);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);
        AddParameter(command, "@FromStudyYearId", SqlDbType.TinyInt, entity.FromStudyYearId);
        AddParameter(command, "@ToStudyYearId", SqlDbType.TinyInt, entity.ToStudyYearId);
        AddParameter(command, "@QualifyingPreservationRecordId", SqlDbType.BigInt, entity.QualifyingPreservationRecordId);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@ChangeReason", SqlDbType.NVarChar, entity.ChangeReason, size: 200);
        AddParameter(command, "@StudentStudyYearHistoryId", SqlDbType.BigInt, entity.StudentStudyYearHistoryId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long studentStudyYearHistoryId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, studentStudyYearHistoryId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long studentStudyYearHistoryId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, studentStudyYearHistoryId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long studentStudyYearHistoryId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.StudentStudyYearHistory
            WHERE StudentStudyYearHistoryId = @StudentStudyYearHistoryId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@StudentStudyYearHistoryId", SqlDbType.BigInt, studentStudyYearHistoryId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Runs the GetByPersonId query.
    /// </summary>
    public static async Task<List<StudentStudyYearHistory>> GetByPersonIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT StudentStudyYearHistoryId, StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangedAt, ChangeReason
            FROM dbo.StudentStudyYearHistory
            WHERE PersonId = @PersonId
            ORDER BY ChangedAt DESC, StudentStudyYearHistoryId DESC;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<StudentStudyYearHistory> items = new List<StudentStudyYearHistory>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentStudyYearHistory(reader));
        }

        return items;
    }

    /// <summary>
    /// Runs the GetByPersonId query.
    /// </summary>
    public static async Task<List<StudentStudyYearHistory>> GetByPersonIdAsync(
        DatabaseTransaction transaction,
        long personId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT StudentStudyYearHistoryId, StudentPersonId, AcademicYearId, FromStudyYearId, ToStudyYearId, QualifyingPreservationRecordId, ChangedAt, ChangeReason
            FROM dbo.StudentStudyYearHistory
            WHERE PersonId = @PersonId
            ORDER BY ChangedAt DESC, StudentStudyYearHistoryId DESC;";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@PersonId", SqlDbType.BigInt, personId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<StudentStudyYearHistory> items = new List<StudentStudyYearHistory>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapStudentStudyYearHistory(reader));
        }

        return items;
    }

    private static StudentStudyYearHistory MapStudentStudyYearHistory(SqlDataReader reader)
    {
        return new StudentStudyYearHistory
        {
            StudentStudyYearHistoryId = reader.GetInt64(0),
            StudentPersonId = reader.GetInt64(1),
            AcademicYearId = reader.GetInt64(2),
            FromStudyYearId = reader.IsDBNull(3) ? null : reader.GetByte(3),
            ToStudyYearId = reader.IsDBNull(4) ? null : reader.GetByte(4),
            QualifyingPreservationRecordId = reader.GetInt64(5),
            ChangedAt = reader.GetDateTime(6),
            ChangeReason = reader.GetString(7),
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
