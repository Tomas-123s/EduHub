using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.Discounts and provides ADO.NET operations for the table.
/// </summary>
public class Discount
{
    public long DiscountId { get; set; }

    public long TeacherSpaceId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DiscountType { get; set; } = string.Empty;

    public decimal DiscountValue { get; set; }

    public DateTime StartsAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.Discounts ordered by primary key.
    /// </summary>
    public static async Task<List<Discount>> GetAllAsync(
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
    public static async Task<List<Discount>> GetAllAsync(
        DatabaseTransaction transaction,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetAllCoreAsync(transaction.Connection, transaction.Transaction, cancellationToken);
    }

    private static async Task<List<Discount>> GetAllCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DiscountId, TeacherSpaceId, Name, DiscountType, DiscountValue, StartsAt, ExpiresAt, IsActive, CreatedAt
            FROM dbo.Discounts
            ORDER BY DiscountId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);

        List<Discount> items = new List<Discount>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapDiscount(reader));
        }

        return items;
    
    }

    /// <summary>
    /// Returns all discounts for one TeacherSpace ordered by primary key.
    /// </summary>
    public static async Task<List<Discount>> GetByTeacherSpaceIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DiscountId, TeacherSpaceId, Name, DiscountType, DiscountValue, StartsAt, ExpiresAt, IsActive, CreatedAt
            FROM dbo.Discounts
            WHERE TeacherSpaceId = @TeacherSpaceId
            ORDER BY DiscountId;";

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<Discount> items = new List<Discount>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(MapDiscount(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static async Task<Discount?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await GetByIdCoreAsync(connection, null, discountId, cancellationToken);
    }

    /// <summary>
    /// Runs GetById inside an existing database transaction.
    /// </summary>
    public static async Task<Discount?> GetByIdAsync(
        DatabaseTransaction transaction,
        long discountId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await GetByIdCoreAsync(transaction.Connection, transaction.Transaction, discountId, cancellationToken);
    }

    private static async Task<Discount?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long discountId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            SELECT DiscountId, TeacherSpaceId, Name, DiscountType, DiscountValue, StartsAt, ExpiresAt, IsActive, CreatedAt
            FROM dbo.Discounts
            WHERE DiscountId = @DiscountId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return MapDiscount(reader);
    
    }

    /// <summary>
    /// Inserts a new row into dbo.Discounts and returns the generated DiscountId.
    /// </summary>
    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        Discount entity, CancellationToken cancellationToken = default)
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
        Discount entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Discount entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Discounts (TeacherSpaceId, Name, DiscountType, DiscountValue, StartsAt, ExpiresAt, IsActive)
            OUTPUT INSERTED.DiscountId
            VALUES (@TeacherSpaceId, @Name, @DiscountType, @DiscountValue, @StartsAt, @ExpiresAt, @IsActive);";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 150);
        AddParameter(command, "@DiscountType", SqlDbType.NVarChar, entity.DiscountType, size: 20);
        AddParameter(command, "@DiscountValue", SqlDbType.Decimal, entity.DiscountValue, precision: 12, scale: 2);
        AddParameter(command, "@StartsAt", SqlDbType.DateTime2, entity.StartsAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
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
        Discount entity, CancellationToken cancellationToken = default)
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
        Discount entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        Discount entity, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.Discounts
            SET TeacherSpaceId = @TeacherSpaceId,
            Name = @Name,
            DiscountType = @DiscountType,
            DiscountValue = @DiscountValue,
            StartsAt = @StartsAt,
            ExpiresAt = @ExpiresAt,
            IsActive = @IsActive
            WHERE DiscountId = @DiscountId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 150);
        AddParameter(command, "@DiscountType", SqlDbType.NVarChar, entity.DiscountType, size: 20);
        AddParameter(command, "@DiscountValue", SqlDbType.Decimal, entity.DiscountValue, precision: 12, scale: 2);
        AddParameter(command, "@StartsAt", SqlDbType.DateTime2, entity.StartsAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, entity.DiscountId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseConnectionFactory connectionFactory,
        long discountId, CancellationToken cancellationToken = default)
    {
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        return await DeleteCoreAsync(connection, null, discountId, cancellationToken);
    }

    /// <summary>
    /// Runs Delete inside an existing database transaction.
    /// </summary>
    public static async Task<bool> DeleteAsync(
        DatabaseTransaction transaction,
        long discountId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        return await DeleteCoreAsync(transaction.Connection, transaction.Transaction, discountId, cancellationToken);
    }

    private static async Task<bool> DeleteCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long discountId, CancellationToken cancellationToken = default)
    {
        const string sql = @"
            DELETE FROM dbo.Discounts
            WHERE DiscountId = @DiscountId;";


        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);

        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    
    }

    private static Discount MapDiscount(SqlDataReader reader)
    {
        return new Discount
        {
            DiscountId = reader.GetInt64(0),
            TeacherSpaceId = reader.GetInt64(1),
            Name = reader.GetString(2),
            DiscountType = reader.GetString(3),
            DiscountValue = reader.GetDecimal(4),
            StartsAt = reader.GetDateTime(5),
            ExpiresAt = reader.IsDBNull(6) ? null : reader.GetDateTime(6),
            IsActive = reader.GetBoolean(7),
            CreatedAt = reader.GetDateTime(8),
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
