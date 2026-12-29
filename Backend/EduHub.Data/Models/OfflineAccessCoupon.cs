using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>ADO.NET operations for prepaid offline access coupon batches and codes.</summary>
public class OfflineAccessCoupon
{
    public long OfflineAccessCouponId { get; set; }
    public long OfflineCouponBatchId { get; set; }
    public byte[] CouponCodeHash { get; set; } = Array.Empty<byte>();
    public byte[]? CouponCodeCiphertext { get; set; }
    public string Status { get; set; } = "Available";
    public long? RedeemedByPersonId { get; set; }
    public long? SpaceMemberId { get; set; }
    public DateTime? RedeemedAt { get; set; }
    public DateTime? AccessExpiresAt { get; set; }

    public static async Task<long> CreatePendingBatchAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherSpace space,
        Person teacher,
        int couponCount,
        decimal unitPrice,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        if (couponCount < 1 || couponCount > 5000) throw new ArgumentOutOfRangeException(nameof(couponCount));
        if (unitPrice < 0) throw new ArgumentOutOfRangeException(nameof(unitPrice));

        const string sql = @"
            INSERT INTO dbo.OfflineCouponBatches
                (TeacherSpaceId, TeacherSpaceIdSnapshot, TeacherSpaceNameSnapshot,
                 TeacherPersonIdSnapshot, TeacherNameSnapshot, CouponCount,
                 UnitPriceSnapshot, TotalAmountSnapshot, Status)
            OUTPUT INSERTED.OfflineCouponBatchId
            VALUES (@SpaceId, @SpaceId, @SpaceName, @TeacherId, @TeacherName,
                    @Count, @UnitPrice, @Total, N'Pending');";
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        await using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@SpaceId", SqlDbType.BigInt, space.TeacherSpaceId);
        AddParameter(command, "@SpaceName", SqlDbType.NVarChar, space.Name, size: 150);
        AddParameter(command, "@TeacherId", SqlDbType.BigInt, teacher.PersonId);
        AddParameter(command, "@TeacherName", SqlDbType.NVarChar, teacher.FullName, size: 200);
        AddParameter(command, "@Count", SqlDbType.Int, couponCount);
        AddMoney(command, "@UnitPrice", unitPrice);
        AddMoney(command, "@Total", decimal.Round(unitPrice * couponCount, 2, MidpointRounding.AwayFromZero));
        return Convert.ToInt64(await command.ExecuteScalarAsync(cancellationToken));
    }

    /// <summary>Confirms a verified gateway payment and stores one-time codes atomically.</summary>
    public static async Task<List<OfflineAccessCoupon>> ConfirmBatchAsync(
        DatabaseTransaction transaction,
        long batchId,
        string provider,
        string providerTransactionId,
        IReadOnlyList<(byte[] Hash, byte[] Ciphertext)> codes,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        if (codes.Count == 0) throw new ArgumentException("A confirmed batch must contain coupons.", nameof(codes));

        const string selectSql = @"
            SELECT CouponCount, TotalAmountSnapshot, Status, PaymentProvider, ProviderTransactionId
            FROM dbo.OfflineCouponBatches WITH (UPDLOCK, HOLDLOCK)
            WHERE OfflineCouponBatchId = @BatchId;";
        int expectedCount;
        decimal expectedAmount;
        string status;
        string? existingProvider;
        string? existingTransaction;
        await using (SqlCommand select = new SqlCommand(selectSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(select, "@BatchId", SqlDbType.BigInt, batchId);
            await using SqlDataReader reader = await select.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Coupon batch was not found.");
            expectedCount = reader.GetInt32(0);
            expectedAmount = reader.GetDecimal(1);
            status = reader.GetString(2);
            existingProvider = reader.IsDBNull(3) ? null : reader.GetString(3);
            existingTransaction = reader.IsDBNull(4) ? null : reader.GetString(4);
        }

        if (status == "Confirmed")
        {
            if (existingProvider != provider || existingTransaction != providerTransactionId)
                throw new InvalidOperationException("The coupon batch was confirmed by a different gateway transaction.");
            return await GetByBatchIdAsync(transaction, batchId, cancellationToken);
        }
        if (status != "Pending") throw new InvalidOperationException("Only a pending coupon batch can be confirmed.");
        if (codes.Count != expectedCount) throw new InvalidOperationException("Generated coupon count does not match the purchase.");

        const string updateSql = @"
            UPDATE dbo.OfflineCouponBatches
            SET Status = N'Confirmed', PaymentProvider = @Provider,
                ProviderTransactionId = @ProviderTransactionId,
                ConfirmedAt = SYSUTCDATETIME(), CouponsGeneratedAt = SYSUTCDATETIME()
            WHERE OfflineCouponBatchId = @BatchId AND Status = N'Pending';";
        await using (SqlCommand update = new SqlCommand(updateSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(update, "@BatchId", SqlDbType.BigInt, batchId);
            AddParameter(update, "@Provider", SqlDbType.NVarChar, provider, size: 40);
            AddParameter(update, "@ProviderTransactionId", SqlDbType.NVarChar, providerTransactionId, size: 150);
            if (await update.ExecuteNonQueryAsync(cancellationToken) != 1)
                throw new InvalidOperationException("Coupon batch confirmation did not update one pending batch.");
        }

        const string insertSql = @"
            INSERT INTO dbo.OfflineAccessCoupons (OfflineCouponBatchId, CouponCodeHash, CouponCodeCiphertext)
            VALUES (@BatchId, @Hash, @Ciphertext);";
        foreach ((byte[] hash, byte[] ciphertext) in codes)
        {
            await using SqlCommand insert = new SqlCommand(insertSql, transaction.Connection, transaction.Transaction);
            AddParameter(insert, "@BatchId", SqlDbType.BigInt, batchId);
            AddParameter(insert, "@Hash", SqlDbType.Binary, hash, size: 32);
            AddParameter(insert, "@Ciphertext", SqlDbType.VarBinary, ciphertext, size: -1);
            await insert.ExecuteNonQueryAsync(cancellationToken);
        }
        return await GetByBatchIdAsync(transaction, batchId, cancellationToken);
    }

    public static async Task<List<OfflineAccessCoupon>> GetByBatchIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long batchId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await GetCoreAsync(connection, null, batchId, cancellationToken);
    }

    private static Task<List<OfflineAccessCoupon>> GetByBatchIdAsync(
        DatabaseTransaction transaction,
        long batchId,
        CancellationToken cancellationToken) => GetCoreAsync(transaction.Connection, transaction.Transaction, batchId, cancellationToken);

    private static async Task<List<OfflineAccessCoupon>> GetCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long batchId,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT c.OfflineAccessCouponId, c.OfflineCouponBatchId, c.CouponCodeHash,
                   c.CouponCodeCiphertext, c.Status, c.RedeemedByPersonId, c.SpaceMemberId,
                   c.RedeemedAt, c.AccessExpiresAt
            FROM dbo.OfflineAccessCoupons c
            INNER JOIN dbo.OfflineCouponBatches b ON b.OfflineCouponBatchId = c.OfflineCouponBatchId
            WHERE c.OfflineCouponBatchId = @BatchId AND b.Status = N'Confirmed'
            ORDER BY c.OfflineAccessCouponId;";
        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@BatchId", SqlDbType.BigInt, batchId);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<OfflineAccessCoupon> items = new List<OfflineAccessCoupon>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(new OfflineAccessCoupon
            {
                OfflineAccessCouponId = reader.GetInt64(0),
                OfflineCouponBatchId = reader.GetInt64(1),
                CouponCodeHash = (byte[])reader[2],
                CouponCodeCiphertext = reader.IsDBNull(3) ? null : (byte[])reader[3],
                Status = reader.GetString(4),
                RedeemedByPersonId = reader.IsDBNull(5) ? null : reader.GetInt64(5),
                SpaceMemberId = reader.IsDBNull(6) ? null : reader.GetInt64(6),
                RedeemedAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
                AccessExpiresAt = reader.IsDBNull(8) ? null : reader.GetDateTime(8)
            });
        }
        return items;
    }

    public static async Task<long> RedeemAsync(
        DatabaseTransaction transaction,
        byte[] codeHash,
        long studentPersonId,
        long studentRoleId,
        DateTime nowUtc,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        const string selectSql = @"
            SELECT c.OfflineAccessCouponId, b.TeacherSpaceIdSnapshot
            FROM dbo.OfflineAccessCoupons c WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.OfflineCouponBatches b ON b.OfflineCouponBatchId = c.OfflineCouponBatchId
            WHERE c.CouponCodeHash = @Hash AND c.Status = N'Available' AND b.Status = N'Confirmed';";
        long couponId;
        long spaceId;
        await using (SqlCommand select = new SqlCommand(selectSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(select, "@Hash", SqlDbType.Binary, codeHash, size: 32);
            await using SqlDataReader reader = await select.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Coupon is invalid, not paid, or already redeemed.");
            couponId = reader.GetInt64(0);
            spaceId = reader.GetInt64(1);
        }

        await SpaceMember.EndExpiredMembershipAsync(transaction, spaceId, studentPersonId, nowUtc, cancellationToken);
        SpaceMember? activeMember = await SpaceMember.GetActiveByTeacherSpaceAndPersonIdAsync(
            transaction, spaceId, studentPersonId, cancellationToken);
        DateTime startsAt = activeMember?.AccessExpiresAt is DateTime existingExpiry && existingExpiry > nowUtc
            ? existingExpiry
            : nowUtc;
        DateTime expiresAt = startsAt.AddMonths(1);
        long memberId;
        if (activeMember is null)
        {
            memberId = await SpaceMember.InsertAsync(transaction, new SpaceMember
            {
                TeacherSpaceId = spaceId,
                PersonId = studentPersonId,
                RoleId = studentRoleId,
                Status = "Active",
                AccessExpiresAt = expiresAt
            }, cancellationToken);
        }
        else
        {
            if (activeMember.AccessExpiresAt is null)
                throw new InvalidOperationException("This student already has non-expiring access to this TeacherSpace.");
            activeMember.AccessExpiresAt = expiresAt;
            if (!await SpaceMember.UpdateAsync(transaction, activeMember, cancellationToken))
                throw new InvalidOperationException("Student membership could not be extended.");
            memberId = activeMember.SpaceMemberId;
        }

        const string updateSql = @"
            UPDATE dbo.OfflineAccessCoupons
            SET Status = N'Redeemed', RedeemedByPersonId = @StudentId,
                SpaceMemberId = @MemberId, RedeemedAt = @RedeemedAt, AccessExpiresAt = @ExpiresAt
            WHERE OfflineAccessCouponId = @CouponId AND Status = N'Available';";
        await using SqlCommand update = new SqlCommand(updateSql, transaction.Connection, transaction.Transaction);
        AddParameter(update, "@StudentId", SqlDbType.BigInt, studentPersonId);
        AddParameter(update, "@MemberId", SqlDbType.BigInt, memberId);
        AddParameter(update, "@RedeemedAt", SqlDbType.DateTime2, nowUtc);
        AddParameter(update, "@ExpiresAt", SqlDbType.DateTime2, expiresAt);
        AddParameter(update, "@CouponId", SqlDbType.BigInt, couponId);
        if (await update.ExecuteNonQueryAsync(cancellationToken) != 1)
            throw new InvalidOperationException("Coupon was redeemed concurrently. Try another coupon.");
        return memberId;
    }

    private static void AddMoney(SqlCommand command, string name, decimal value)
    {
        SqlParameter parameter = command.Parameters.Add(name, SqlDbType.Decimal);
        parameter.Precision = 12;
        parameter.Scale = 2;
        parameter.Value = value;
    }

    private static void AddParameter(SqlCommand command, string name, SqlDbType type, object value, int size = 0)
    {
        SqlParameter parameter = command.Parameters.Add(name, type);
        if (size != 0) parameter.Size = size;
        parameter.Value = value;
    }
}
