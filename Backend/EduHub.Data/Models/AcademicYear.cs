using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.AcademicYears and provides ADO.NET operations for the table.
/// </summary>
public class AcademicYear
{
    public long AcademicYearId { get; set; }

    public string Name { get; set; } = string.Empty;

    public DateTime StartDate { get; set; }

    public DateTime EndDate { get; set; }

    public short PreservationGracePeriodDays { get; set; } = 30;

    public decimal? PreservationPrice { get; set; }

    public bool IsPreservationActive { get; set; } = false;

    public bool IsActive { get; set; } = false;

    /// <summary>
    /// Returns all rows from dbo.AcademicYears ordered by primary key.
    /// </summary>
    public static async Task<List<AcademicYear>> GetAllAsync(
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
    public static async Task<List<AcademicYear>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<AcademicYear>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AcademicYearId, Name, StartDate, EndDate, PreservationGracePeriodDays, PreservationPrice, IsPreservationActive, IsActive
            FROM dbo.AcademicYears
            ORDER BY AcademicYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<AcademicYear> items = new List<AcademicYear>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapAcademicYear(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<AcademicYear?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long academicYearId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, academicYearId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<AcademicYear?> GetByIdAsync(
        DatabaseTransaction transaction,
        long academicYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, academicYearId, cancellationToken);
    }

    private static async Task<AcademicYear?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long academicYearId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT AcademicYearId, Name, StartDate, EndDate, PreservationGracePeriodDays, PreservationPrice, IsPreservationActive, IsActive
            FROM dbo.AcademicYears
            WHERE AcademicYearId = @AcademicYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, academicYearId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapAcademicYear(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.AcademicYears and returns the generated AcademicYearId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        AcademicYear entity, CancellationToken cancellationToken = default)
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
        AcademicYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AcademicYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.AcademicYears (Name, StartDate, EndDate, PreservationGracePeriodDays, PreservationPrice, IsPreservationActive, IsActive)
            OUTPUT INSERTED.AcademicYearId
            VALUES (@Name, @StartDate, @EndDate, @PreservationGracePeriodDays, @PreservationPrice, @IsPreservationActive, @IsActive);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@StartDate", SqlDbType.Date, entity.StartDate);
        AddParameter(command, "@EndDate", SqlDbType.Date, entity.EndDate);
        AddParameter(command, "@PreservationGracePeriodDays", SqlDbType.SmallInt, entity.PreservationGracePeriodDays);
        AddParameter(command, "@PreservationPrice", SqlDbType.Decimal, entity.PreservationPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPreservationActive", SqlDbType.Bit, entity.IsPreservationActive);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);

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
        AcademicYear entity, CancellationToken cancellationToken = default)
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
        AcademicYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        AcademicYear entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.AcademicYears
            SET Name = @Name,
            StartDate = @StartDate,
            EndDate = @EndDate,
            PreservationGracePeriodDays = @PreservationGracePeriodDays,
            PreservationPrice = @PreservationPrice,
            IsPreservationActive = @IsPreservationActive,
            IsActive = @IsActive
            WHERE AcademicYearId = @AcademicYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 50);
        AddParameter(command, "@StartDate", SqlDbType.Date, entity.StartDate);
        AddParameter(command, "@EndDate", SqlDbType.Date, entity.EndDate);
        AddParameter(command, "@PreservationGracePeriodDays", SqlDbType.SmallInt, entity.PreservationGracePeriodDays);
        AddParameter(command, "@PreservationPrice", SqlDbType.Decimal, entity.PreservationPrice, precision: 12, scale: 2);
        AddParameter(command, "@IsPreservationActive", SqlDbType.Bit, entity.IsPreservationActive);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, entity.AcademicYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long academicYearId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, academicYearId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long academicYearId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, academicYearId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long academicYearId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.AcademicYears
            WHERE AcademicYearId = @AcademicYearId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@AcademicYearId", SqlDbType.BigInt, academicYearId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    private static AcademicYear MapAcademicYear(SqlDataReader reader)
    {
        return new AcademicYear
        {
            AcademicYearId = reader.GetInt64(0),
            Name = reader.GetString(1),
            StartDate = reader.GetDateTime(2),
            EndDate = reader.GetDateTime(3),
            PreservationGracePeriodDays = reader.GetInt16(4),
            PreservationPrice = reader.IsDBNull(5) ? null : reader.GetDecimal(5),
            IsPreservationActive = reader.GetBoolean(6),
            IsActive = reader.GetBoolean(7),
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
