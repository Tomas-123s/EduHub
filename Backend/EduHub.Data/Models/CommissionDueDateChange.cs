using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.CommissionDueDateChanges and provides ADO.NET operations for the table.
/// </summary>
public class CommissionDueDateChange
{
    public long CommissionDueDateChangeId { get; set; }

    public long MonthlyCommissionStatementId { get; set; }

    public string ChangeType { get; set; } = string.Empty;

    public DateTime PreviousDueAt { get; set; }

    public DateTime? NewDueAt { get; set; }

    public string Reason { get; set; } = string.Empty;

    public long ChangedByPersonId { get; set; }

    public string ChangedByNameSnapshot { get; set; } = string.Empty;

    public DateTime ChangedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.CommissionDueDateChanges ordered by primary key.
    /// </summary>
    public static List<CommissionDueDateChange> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT CommissionDueDateChangeId, MonthlyCommissionStatementId, ChangeType, PreviousDueAt, NewDueAt, Reason, ChangedByPersonId, ChangedByNameSnapshot, ChangedAt
            FROM dbo.CommissionDueDateChanges
            ORDER BY CommissionDueDateChangeId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<CommissionDueDateChange> items = new List<CommissionDueDateChange>();
        while (reader.Read())
        {
            items.Add(MapCommissionDueDateChange(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static CommissionDueDateChange? GetById(DatabaseConnectionFactory connectionFactory, long commissionDueDateChangeId)
    {
        const string sql = @"
            SELECT CommissionDueDateChangeId, MonthlyCommissionStatementId, ChangeType, PreviousDueAt, NewDueAt, Reason, ChangedByPersonId, ChangedByNameSnapshot, ChangedAt
            FROM dbo.CommissionDueDateChanges
            WHERE CommissionDueDateChangeId = @CommissionDueDateChangeId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CommissionDueDateChangeId", SqlDbType.BigInt, commissionDueDateChangeId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapCommissionDueDateChange(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.CommissionDueDateChanges and returns the generated CommissionDueDateChangeId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, CommissionDueDateChange entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.CommissionDueDateChanges (MonthlyCommissionStatementId, ChangeType, PreviousDueAt, NewDueAt, Reason, ChangedByPersonId, ChangedByNameSnapshot)
            OUTPUT INSERTED.CommissionDueDateChangeId
            VALUES (@MonthlyCommissionStatementId, @ChangeType, @PreviousDueAt, @NewDueAt, @Reason, @ChangedByPersonId, @ChangedByNameSnapshot);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@ChangeType", SqlDbType.NVarChar, entity.ChangeType, size: 20);
        AddParameter(command, "@PreviousDueAt", SqlDbType.DateTime2, entity.PreviousDueAt);
        AddParameter(command, "@NewDueAt", SqlDbType.DateTime2, entity.NewDueAt);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);
        AddParameter(command, "@ChangedByNameSnapshot", SqlDbType.NVarChar, entity.ChangedByNameSnapshot, size: 200);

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
    public static bool Update(DatabaseConnectionFactory connectionFactory, CommissionDueDateChange entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.CommissionDueDateChanges
            SET MonthlyCommissionStatementId = @MonthlyCommissionStatementId,
            ChangeType = @ChangeType,
            PreviousDueAt = @PreviousDueAt,
            NewDueAt = @NewDueAt,
            Reason = @Reason,
            ChangedByPersonId = @ChangedByPersonId,
            ChangedByNameSnapshot = @ChangedByNameSnapshot,
            ChangedAt = @ChangedAt
            WHERE CommissionDueDateChangeId = @CommissionDueDateChangeId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@MonthlyCommissionStatementId", SqlDbType.BigInt, entity.MonthlyCommissionStatementId);
        AddParameter(command, "@ChangeType", SqlDbType.NVarChar, entity.ChangeType, size: 20);
        AddParameter(command, "@PreviousDueAt", SqlDbType.DateTime2, entity.PreviousDueAt);
        AddParameter(command, "@NewDueAt", SqlDbType.DateTime2, entity.NewDueAt);
        AddParameter(command, "@Reason", SqlDbType.NVarChar, entity.Reason, size: 1000);
        AddParameter(command, "@ChangedByPersonId", SqlDbType.BigInt, entity.ChangedByPersonId);
        AddParameter(command, "@ChangedByNameSnapshot", SqlDbType.NVarChar, entity.ChangedByNameSnapshot, size: 200);
        AddParameter(command, "@ChangedAt", SqlDbType.DateTime2, entity.ChangedAt);
        AddParameter(command, "@CommissionDueDateChangeId", SqlDbType.BigInt, entity.CommissionDueDateChangeId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long commissionDueDateChangeId)
    {
        const string sql = @"
            DELETE FROM dbo.CommissionDueDateChanges
            WHERE CommissionDueDateChangeId = @CommissionDueDateChangeId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@CommissionDueDateChangeId", SqlDbType.BigInt, commissionDueDateChangeId);

        return command.ExecuteNonQuery() > 0;
    }

    private static CommissionDueDateChange MapCommissionDueDateChange(SqlDataReader reader)
    {
        return new CommissionDueDateChange
        {
            CommissionDueDateChangeId = reader.GetInt64(0),
            MonthlyCommissionStatementId = reader.GetInt64(1),
            ChangeType = reader.GetString(2),
            PreviousDueAt = reader.GetDateTime(3),
            NewDueAt = reader.IsDBNull(4) ? null : reader.GetDateTime(4),
            Reason = reader.GetString(5),
            ChangedByPersonId = reader.GetInt64(6),
            ChangedByNameSnapshot = reader.GetString(7),
            ChangedAt = reader.GetDateTime(8),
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
