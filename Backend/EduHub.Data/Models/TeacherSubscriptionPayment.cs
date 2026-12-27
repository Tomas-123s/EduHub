using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Represents one row in dbo.TeacherSubscriptionPayments and provides ADO.NET operations for the table.
/// </summary>
public class TeacherSubscriptionPayment
{
    public long TeacherSubscriptionPaymentId { get; set; }

    public long? TeacherSubscriptionId { get; set; }

    public long SubscriptionIdSnapshot { get; set; }

    public long TeacherSpaceIdSnapshot { get; set; }

    public long TeacherPersonIdSnapshot { get; set; }

    public string TeacherNameSnapshot { get; set; } = string.Empty;

    public string TeacherPhoneSnapshot { get; set; } = string.Empty;

    public string PlanNameSnapshot { get; set; } = string.Empty;

    public decimal AmountSnapshot { get; set; }

    public string Status { get; set; } = "Pending";

    public DateTime CreatedAt { get; set; }

    public DateTime? ConfirmedAt { get; set; }

    /// <summary>
    /// Returns all rows from dbo.TeacherSubscriptionPayments ordered by primary key.
    /// </summary>
    public static List<TeacherSubscriptionPayment> GetAll(DatabaseConnectionFactory connectionFactory)
    {
        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            ORDER BY TeacherSubscriptionPaymentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        using SqlDataReader reader = command.ExecuteReader();

        List<TeacherSubscriptionPayment> items = new List<TeacherSubscriptionPayment>();
        while (reader.Read())
        {
            items.Add(MapTeacherSubscriptionPayment(reader));
        }

        return items;
    }

    /// <summary>
    /// Returns one row by primary key, or null when no row exists.
    /// </summary>
    public static TeacherSubscriptionPayment? GetById(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionPaymentId)
    {
        const string sql = @"
            SELECT TeacherSubscriptionPaymentId, TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, Status, CreatedAt, ConfirmedAt
            FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionPaymentId = @TeacherSubscriptionPaymentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionPaymentId", SqlDbType.BigInt, teacherSubscriptionPaymentId);

        using SqlDataReader reader = command.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        return MapTeacherSubscriptionPayment(reader);
    }

    /// <summary>
    /// Inserts a new row into dbo.TeacherSubscriptionPayments and returns the generated TeacherSubscriptionPaymentId.
    /// </summary>
    public static long Insert(DatabaseConnectionFactory connectionFactory, TeacherSubscriptionPayment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            INSERT INTO dbo.TeacherSubscriptionPayments (TeacherSubscriptionId, SubscriptionIdSnapshot, TeacherSpaceIdSnapshot, TeacherPersonIdSnapshot, TeacherNameSnapshot, TeacherPhoneSnapshot, PlanNameSnapshot, AmountSnapshot, Status, ConfirmedAt)
            OUTPUT INSERTED.TeacherSubscriptionPaymentId
            VALUES (@TeacherSubscriptionId, @SubscriptionIdSnapshot, @TeacherSpaceIdSnapshot, @TeacherPersonIdSnapshot, @TeacherNameSnapshot, @TeacherPhoneSnapshot, @PlanNameSnapshot, @AmountSnapshot, @Status, @ConfirmedAt);";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);
        AddParameter(command, "@SubscriptionIdSnapshot", SqlDbType.BigInt, entity.SubscriptionIdSnapshot);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@PlanNameSnapshot", SqlDbType.NVarChar, entity.PlanNameSnapshot, size: 100);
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
    public static bool Update(DatabaseConnectionFactory connectionFactory, TeacherSubscriptionPayment entity)
    {
        ArgumentNullException.ThrowIfNull(entity);

        const string sql = @"
            UPDATE dbo.TeacherSubscriptionPayments
            SET TeacherSubscriptionId = @TeacherSubscriptionId,
            SubscriptionIdSnapshot = @SubscriptionIdSnapshot,
            TeacherSpaceIdSnapshot = @TeacherSpaceIdSnapshot,
            TeacherPersonIdSnapshot = @TeacherPersonIdSnapshot,
            TeacherNameSnapshot = @TeacherNameSnapshot,
            TeacherPhoneSnapshot = @TeacherPhoneSnapshot,
            PlanNameSnapshot = @PlanNameSnapshot,
            AmountSnapshot = @AmountSnapshot,
            Status = @Status,
            ConfirmedAt = @ConfirmedAt
            WHERE TeacherSubscriptionPaymentId = @TeacherSubscriptionPaymentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionId", SqlDbType.BigInt, entity.TeacherSubscriptionId);
        AddParameter(command, "@SubscriptionIdSnapshot", SqlDbType.BigInt, entity.SubscriptionIdSnapshot);
        AddParameter(command, "@TeacherSpaceIdSnapshot", SqlDbType.BigInt, entity.TeacherSpaceIdSnapshot);
        AddParameter(command, "@TeacherPersonIdSnapshot", SqlDbType.BigInt, entity.TeacherPersonIdSnapshot);
        AddParameter(command, "@TeacherNameSnapshot", SqlDbType.NVarChar, entity.TeacherNameSnapshot, size: 200);
        AddParameter(command, "@TeacherPhoneSnapshot", SqlDbType.NVarChar, entity.TeacherPhoneSnapshot, size: 32);
        AddParameter(command, "@PlanNameSnapshot", SqlDbType.NVarChar, entity.PlanNameSnapshot, size: 100);
        AddParameter(command, "@AmountSnapshot", SqlDbType.Decimal, entity.AmountSnapshot, precision: 12, scale: 2);
        AddParameter(command, "@Status", SqlDbType.NVarChar, entity.Status, size: 20);
        AddParameter(command, "@ConfirmedAt", SqlDbType.DateTime2, entity.ConfirmedAt);
        AddParameter(command, "@TeacherSubscriptionPaymentId", SqlDbType.BigInt, entity.TeacherSubscriptionPaymentId);

        return command.ExecuteNonQuery() > 0;
    }

    /// <summary>
    /// Deletes one row by primary key.
    /// </summary>
    public static bool Delete(DatabaseConnectionFactory connectionFactory, long teacherSubscriptionPaymentId)
    {
        const string sql = @"
            DELETE FROM dbo.TeacherSubscriptionPayments
            WHERE TeacherSubscriptionPaymentId = @TeacherSubscriptionPaymentId;";

        using SqlConnection connection = connectionFactory.CreateConnection();
        connection.Open();

        using SqlCommand command = new SqlCommand(sql, connection);
        AddParameter(command, "@TeacherSubscriptionPaymentId", SqlDbType.BigInt, teacherSubscriptionPaymentId);

        return command.ExecuteNonQuery() > 0;
    }

    private static TeacherSubscriptionPayment MapTeacherSubscriptionPayment(SqlDataReader reader)
    {
        return new TeacherSubscriptionPayment
        {
            TeacherSubscriptionPaymentId = reader.GetInt64(0),
            TeacherSubscriptionId = reader.IsDBNull(1) ? null : reader.GetInt64(1),
            SubscriptionIdSnapshot = reader.GetInt64(2),
            TeacherSpaceIdSnapshot = reader.GetInt64(3),
            TeacherPersonIdSnapshot = reader.GetInt64(4),
            TeacherNameSnapshot = reader.GetString(5),
            TeacherPhoneSnapshot = reader.GetString(6),
            PlanNameSnapshot = reader.GetString(7),
            AmountSnapshot = reader.GetDecimal(8),
            Status = reader.GetString(9),
            CreatedAt = reader.GetDateTime(10),
            ConfirmedAt = reader.IsDBNull(11) ? null : reader.GetDateTime(11),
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
