using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>Maps Paymob's order ID to an internal payment record for authenticated callbacks.</summary>
public class PaymobPaymentOrderLink
{
    public long PaymobOrderId { get; set; }
    public string PaymentType { get; set; } = string.Empty;
    public long InternalRecordId { get; set; }

    public static async Task SaveAsync(
        DatabaseConnectionFactory connectionFactory,
        long paymobOrderId,
        string paymentType,
        long internalRecordId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        const string sql = @"
            IF EXISTS (SELECT 1 FROM dbo.PaymobPaymentOrderLinks WHERE PaymobOrderId = @OrderId)
            BEGIN
                IF NOT EXISTS
                   (SELECT 1 FROM dbo.PaymobPaymentOrderLinks
                    WHERE PaymobOrderId = @OrderId AND PaymentType = @PaymentType AND InternalRecordId = @RecordId)
                    THROW 51000, 'Paymob order is already linked to a different payment.', 1;
            END
            ELSE
                INSERT INTO dbo.PaymobPaymentOrderLinks (PaymobOrderId, PaymentType, InternalRecordId)
                VALUES (@OrderId, @PaymentType, @RecordId);";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@OrderId", SqlDbType.BigInt, paymobOrderId);
        AddParameter(command, "@PaymentType", SqlDbType.NVarChar, paymentType, 30);
        AddParameter(command, "@RecordId", SqlDbType.BigInt, internalRecordId);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public static async Task<PaymobPaymentOrderLink?> GetByPaymobOrderIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long paymobOrderId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        const string sql = @"
            SELECT PaymobOrderId, PaymentType, InternalRecordId
            FROM dbo.PaymobPaymentOrderLinks WHERE PaymobOrderId = @OrderId;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@OrderId", SqlDbType.BigInt, paymobOrderId);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken)
            ? new PaymobPaymentOrderLink
            {
                PaymobOrderId = reader.GetInt64(0),
                PaymentType = reader.GetString(1),
                InternalRecordId = reader.GetInt64(2)
            }
            : null;
    }

    private static void AddParameter(SqlCommand command, string name, SqlDbType type, object value, int size = 0)
    {
        SqlParameter parameter = command.Parameters.Add(name, type);
        if (size > 0) parameter.Size = size;
        parameter.Value = value;
    }
}
