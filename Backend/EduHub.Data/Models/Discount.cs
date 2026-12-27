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
    public static List<Discount> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT DiscountId, TeacherSpaceId, Name, DiscountType, DiscountValue, StartsAt, ExpiresAt, IsActive, CreatedAt
            FROM dbo.Discounts
            ORDER BY DiscountId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<Discount> items = new List<Discount>();
        while (reader.Read())
        {
            items.Add(MapDiscount(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static Discount? GetById(DatabaseConnectionFactory connectionFactory, long discountId)
    {
        const string sql = @"
            SELECT DiscountId, TeacherSpaceId, Name, DiscountType, DiscountValue, StartsAt, ExpiresAt, IsActive, CreatedAt
            FROM dbo.Discounts
            WHERE DiscountId = @DiscountId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapDiscount(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.Discounts and returns the generated DiscountId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, Discount entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.Discounts (TeacherSpaceId, Name, DiscountType, DiscountValue, StartsAt, ExpiresAt, IsActive)
            OUTPUT INSERTED.DiscountId
            VALUES (@TeacherSpaceId, @Name, @DiscountType, @DiscountValue, @StartsAt, @ExpiresAt, @IsActive);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 150);
        AddParameter(command, "@DiscountType", SqlDbType.NVarChar, entity.DiscountType, size: 20);
        AddParameter(command, "@DiscountValue", SqlDbType.Decimal, entity.DiscountValue, precision: 12, scale: 2);
        AddParameter(command, "@StartsAt", SqlDbType.DateTime2, entity.StartsAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);

        object? result = command.ExecuteScalar();
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the row did not return an identity value.");
        }

        return Convert.ToInt64(result);
    }

    /// <summary>
    /// Updates an existing row by primary key.
    /// </summary>
    public static bool Update(DatabaseConnectionFactory connectionFactory, Discount entity)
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

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, entity.TeacherSpaceId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 150);
        AddParameter(command, "@DiscountType", SqlDbType.NVarChar, entity.DiscountType, size: 20);
        AddParameter(command, "@DiscountValue", SqlDbType.Decimal, entity.DiscountValue, precision: 12, scale: 2);
        AddParameter(command, "@StartsAt", SqlDbType.DateTime2, entity.StartsAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, entity.DiscountId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long discountId)
    {
        const string sql = @"
            DELETE FROM dbo.Discounts
            WHERE DiscountId = @DiscountId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@DiscountId", SqlDbType.BigInt, discountId);

        return command.ExecuteNonQuery() > 0;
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
