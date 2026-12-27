using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.MonthlyCommissionSettlements and provides ADO.NET operations for the table.
/// </summary>
public class MonthlyCommissionSettlement
{
    public long MonthlyCommissionSettlementId { get; set; }

    public long MonthlyCommissionStatementId { get; set; }

    public decimal AmountSnapshot { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.MonthlyCommissionSettlements ordered by primary key.
    /// </summary>
    public static List<MonthlyCommissionSettlement> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementId, MonthlyCommissionStatementId, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.MonthlyCommissionSettlements
            ORDER BY MonthlyCommissionSettlementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<MonthlyCommissionSettlement> items = new List<MonthlyCommissionSettlement>();
        while (reader.Read())
        {
            items.Add(MapMonthlyCommissionSettlement(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static MonthlyCommissionSettlement? GetById(DatabaseConnectionFactory connectionFactory, long monthlyCommissionSettlementId)
    {
        const string sql = @"
            SELECT MonthlyCommissionSettlementId, MonthlyCommissionStatementId, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.MonthlyCommissionSettlements
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapMonthlyCommissionSettlement(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.MonthlyCommissionSettlements and returns the generated MonthlyCommissionSettlementId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, MonthlyCommissionSettlement entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.MonthlyCommissionSettlements (MonthlyCommissionStatementId, AmountSnapshot, Status, ConfirmedAt)
            OUTPUT INSERTED.MonthlyCommissionSettlementId
            VALUES (@MonthlyCommissionStatementId, @AmountSnapshot, @Status, @ConfirmedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@AmountSnapshot", SqlDbType.Decimal, entity.AmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, MonthlyCommissionSettlement entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.MonthlyCommissionSettlements
            SET MonthlyCommissionStatementId = @MonthlyCommissionStatementId,
            AmountSnapshot = @AmountSnapshot,
            Status = @Status,
            ConfirmedAt = @ConfirmedAt
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@AmountSnapshot", SqlDbType.Decimal, entity.AmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, entity.MonthlyCommissionSettlementId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long monthlyCommissionSettlementId)
    {
        const string sql = @"
            DELETE FROM dbo.MonthlyCommissionSettlements
            WHERE MonthlyCommissionSettlementId = @MonthlyCommissionSettlementId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionSettlementId", SqlDbType.BigInt, monthlyCommissionSettlementId);

        return command.ExecuteNonQuery() > 0;
    }

    private static MonthlyCommissionSettlement MapMonthlyCommissionSettlement(SqlDataReader reader)
    {
        return new MonthlyCommissionSettlement
        {
            MonthlyCommissionSettlementId = reader.GetInt64(0),
            MonthlyCommissionStatementId = reader.GetInt64(1),
            AmountSnapshot = reader.GetDecimal(2),
            Status = reader.GetString(3),
            CreatedAt = reader.GetDateTime(4),
            ConfirmedAt = reader.IsDBNull(5) ? null : reader.GetDateTime(5),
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
