using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>Immutable purchase details for one prepaid offline coupon batch.</summary>
public class OfflineCouponBatch
{
    public long OfflineCouponBatchId { get; set; }
    public long? TeacherSpaceId { get; set; }
    public long TeacherSpaceIdSnapshot { get; set; }
    public string TeacherSpaceNameSnapshot { get; set; } = string.Empty;
    public long TeacherPersonIdSnapshot { get; set; }
    public string TeacherNameSnapshot { get; set; } = string.Empty;
    public int CouponCount { get; set; }
    public decimal UnitPriceSnapshot { get; set; }
    public decimal TotalAmountSnapshot { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; }

    public static async Task<OfflineCouponBatch?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long batchId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        const string sql = @"
            SELECT OfflineCouponBatchId, TeacherSpaceId, TeacherSpaceIdSnapshot,
                   TeacherSpaceNameSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot,
                   CouponCount, UnitPriceSnapshot, TotalAmountSnapshot, Status, CreatedAt
            FROM dbo.OfflineCouponBatches WHERE OfflineCouponBatchId = @BatchId;";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        command.Parameters.Add("@BatchId", SqlDbType.BigInt).Value = batchId;
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new OfflineCouponBatch
        {
            OfflineCouponBatchId = reader.GetInt64(0),
            TeacherSpaceId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            TeacherSpaceIdSnapshot = reader.GetInt64(2),
            TeacherSpaceNameSnapshot = reader.GetString(3),
            TeacherPersonIdSnapshot = reader.GetInt64(4),
            TeacherNameSnapshot = reader.GetString(5),
            CouponCount = reader.GetInt32(6),
            UnitPriceSnapshot = reader.GetDecimal(7),
            TotalAmountSnapshot = reader.GetDecimal(8),
            Status = reader.GetString(9),
            CreatedAt = reader.GetDateTime(10)
        };
    }
}
