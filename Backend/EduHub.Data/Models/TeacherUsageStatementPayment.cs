using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>ADO.NET payment operations for one teacher video-fee statement.</summary>
public class TeacherUsageStatementPayment
{
    public long TeacherUsageStatementPaymentId { get; set; }
    public long TeacherUsageStatementId { get; set; }
    public decimal AmountSnapshot { get; set; }
    public string? PaymentProvider { get; set; }
    public string? ProviderTransactionId { get; set; }
    public string Status { get; set; } = "Pending";
    public DateTime CreatedAt { get; set; }
    public DateTime? ConfirmedAt { get; set; }

    public static async Task<(long PaymentId, decimal Amount)> CreatePendingAsync(
        DatabaseTransaction transaction,
        long statementId,
        CancellationToken cancellationToken = default)
    {
        const string selectSql = @"
            SELECT TotalVideoFeeAmount, Status
            FROM dbo.TeacherUsageStatements WITH (UPDLOCK, HOLDLOCK)
            WHERE TeacherUsageStatementId = @StatementId;";
        decimal amount;
        string statementStatus;
        await using (SqlCommand select = new SqlCommand(selectSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(select, "@StatementId", SqlDbType.BigInt, statementId);
            await using SqlDataReader reader = await select.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Usage statement was not found.");
            amount = reader.GetDecimal(0);
            statementStatus = reader.GetString(1);
        }
        if (statementStatus == "Confirmed") throw new InvalidOperationException("This usage statement is already paid.");
        if (amount <= 0) throw new InvalidOperationException("A zero-value usage statement does not need payment.");

        const string pendingSql = @"
            SELECT TeacherUsageStatementPaymentId, AmountSnapshot
            FROM dbo.TeacherUsageStatementPayments WITH (UPDLOCK, HOLDLOCK)
            WHERE TeacherUsageStatementId = @StatementId AND Status = N'Pending';";
        await using (SqlCommand pending = new SqlCommand(pendingSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(pending, "@StatementId", SqlDbType.BigInt, statementId);
            await using SqlDataReader reader = await pending.ExecuteReaderAsync(cancellationToken);
            if (await reader.ReadAsync(cancellationToken)) return (reader.GetInt64(0), reader.GetDecimal(1));
        }

        const string insertSql = @"
            INSERT INTO dbo.TeacherUsageStatementPayments (TeacherUsageStatementId, AmountSnapshot, Status)
            OUTPUT INSERTED.TeacherUsageStatementPaymentId
            VALUES (@StatementId, @Amount, N'Pending');";
        await using (SqlCommand insert = new SqlCommand(insertSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(insert, "@StatementId", SqlDbType.BigInt, statementId);
            AddMoney(insert, "@Amount", amount);
            long paymentId = Convert.ToInt64(await insert.ExecuteScalarAsync(cancellationToken));
            const string updateStatementSql = @"
                UPDATE dbo.TeacherUsageStatements SET Status = N'PendingPayment'
                WHERE TeacherUsageStatementId = @StatementId;";
            await using SqlCommand updateStatement = new SqlCommand(updateStatementSql, transaction.Connection, transaction.Transaction);
            AddParameter(updateStatement, "@StatementId", SqlDbType.BigInt, statementId);
            await updateStatement.ExecuteNonQueryAsync(cancellationToken);
            return (paymentId, amount);
        }
    }

    public static async Task ConfirmAsync(
        DatabaseTransaction transaction,
        long statementId,
        string provider,
        string providerTransactionId,
        decimal amountPaid,
        CancellationToken cancellationToken = default)
    {
        const string selectSql = @"
            SELECT s.TotalVideoFeeAmount, p.TeacherUsageStatementPaymentId, p.AmountSnapshot,
                   p.Status, p.PaymentProvider, p.ProviderTransactionId
            FROM dbo.TeacherUsageStatements s WITH (UPDLOCK, HOLDLOCK)
            INNER JOIN dbo.TeacherUsageStatementPayments p WITH (UPDLOCK, HOLDLOCK)
                ON p.TeacherUsageStatementId = s.TeacherUsageStatementId
            WHERE s.TeacherUsageStatementId = @StatementId
              AND p.TeacherUsageStatementPaymentId =
                  (SELECT MAX(p2.TeacherUsageStatementPaymentId)
                   FROM dbo.TeacherUsageStatementPayments p2
                   WHERE p2.TeacherUsageStatementId = s.TeacherUsageStatementId);";
        long paymentId;
        decimal expectedAmount;
        string status;
        string? existingProvider;
        string? existingTransaction;
        await using (SqlCommand select = new SqlCommand(selectSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(select, "@StatementId", SqlDbType.BigInt, statementId);
            await using SqlDataReader reader = await select.ExecuteReaderAsync(cancellationToken);
            if (!await reader.ReadAsync(cancellationToken)) throw new InvalidOperationException("Usage statement payment was not found.");
            decimal statementAmount = reader.GetDecimal(0);
            paymentId = reader.GetInt64(1);
            expectedAmount = reader.GetDecimal(2);
            status = reader.GetString(3);
            existingProvider = reader.IsDBNull(4) ? null : reader.GetString(4);
            existingTransaction = reader.IsDBNull(5) ? null : reader.GetString(5);
            if (statementAmount != expectedAmount) throw new InvalidOperationException("Usage statement payment snapshot does not match its statement.");
        }
        if (amountPaid != expectedAmount) throw new InvalidOperationException("Gateway amount does not match the usage statement.");
        if (status == "Confirmed")
        {
            if (existingProvider != provider || existingTransaction != providerTransactionId)
                throw new InvalidOperationException("Usage statement was confirmed by a different transaction.");
            return;
        }
        if (status != "Pending") throw new InvalidOperationException("Only a pending statement payment can be confirmed.");

        const string updatePaymentSql = @"
            UPDATE dbo.TeacherUsageStatementPayments
            SET Status = N'Confirmed', PaymentProvider = @Provider,
                ProviderTransactionId = @TransactionId, ConfirmedAt = SYSUTCDATETIME()
            WHERE TeacherUsageStatementPaymentId = @PaymentId AND Status = N'Pending';";
        await using (SqlCommand update = new SqlCommand(updatePaymentSql, transaction.Connection, transaction.Transaction))
        {
            AddParameter(update, "@Provider", SqlDbType.NVarChar, provider, size: 40);
            AddParameter(update, "@TransactionId", SqlDbType.NVarChar, providerTransactionId, size: 150);
            AddParameter(update, "@PaymentId", SqlDbType.BigInt, paymentId);
            if (await update.ExecuteNonQueryAsync(cancellationToken) != 1)
                throw new InvalidOperationException("Statement payment was confirmed concurrently.");
        }

        const string updateStatement = @"
            UPDATE dbo.TeacherUsageStatements SET Status = N'Confirmed'
            WHERE TeacherUsageStatementId = @StatementId;
            UPDATE dbo.VideoUsageFees SET Status = N'Paid'
            WHERE TeacherUsageStatementId = @StatementId AND Status = N'Billed';";
        await using SqlCommand statementCommand = new SqlCommand(updateStatement, transaction.Connection, transaction.Transaction);
        AddParameter(statementCommand, "@StatementId", SqlDbType.BigInt, statementId);
        await statementCommand.ExecuteNonQueryAsync(cancellationToken);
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
        if (size > 0) parameter.Size = size;
        parameter.Value = value;
    }
}
