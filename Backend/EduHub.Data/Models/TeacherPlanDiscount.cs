using System.Data;
using Microsoft.Data.SqlClient;

namespace EduHub.Data.Models;

/// <summary>
/// Represents a discount offer attached to one teacher subscription plan.
/// Database access only; offer rules are enforced by the Business layer.
/// </summary>
public class TeacherPlanDiscount
{
    public long TeacherPlanDiscountId { get; set; }

    public long TeacherPlanId { get; set; }

    public string Name { get; set; } = string.Empty;

    public string DiscountType { get; set; } = string.Empty;

    public decimal DiscountValue { get; set; }

    public string UsageMode { get; set; } = string.Empty;

    public int? MaxUsesPerTeacher { get; set; }

    public DateTime? StartsAt { get; set; }

    public DateTime? ExpiresAt { get; set; }

    public bool IsActive { get; set; }

    public DateTime CreatedAt { get; set; }

    public static async Task<List<TeacherPlanDiscount>> GetByPlanIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await GetByPlanIdCoreAsync(connection, null, teacherPlanId, cancellationToken);
    }

    public static async Task<List<TeacherPlanDiscount>> GetByPlanIdAsync(
        DatabaseTransaction transaction,
        long teacherPlanId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return await GetByPlanIdCoreAsync(
            transaction.Connection,
            transaction.Transaction,
            teacherPlanId,
            cancellationToken);
    }

    private static async Task<List<TeacherPlanDiscount>> GetByPlanIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherPlanId,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT TeacherPlanDiscountId, TeacherPlanId, Name, DiscountType, DiscountValue,
                   UsageMode, MaxUsesPerTeacher, StartsAt, ExpiresAt, IsActive, CreatedAt
            FROM dbo.TeacherPlanDiscounts
            WHERE TeacherPlanId = @TeacherPlanId
            ORDER BY CreatedAt DESC, TeacherPlanDiscountId DESC;";

        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, teacherPlanId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        List<TeacherPlanDiscount> items = new List<TeacherPlanDiscount>();
        while (await reader.ReadAsync(cancellationToken))
        {
            items.Add(Map(reader));
        }

        return items;
    }

    public static async Task<TeacherPlanDiscount?> GetByIdAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherPlanDiscountId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await GetByIdCoreAsync(connection, null, teacherPlanDiscountId, cancellationToken);
    }

    public static async Task<TeacherPlanDiscount?> GetByIdAsync(
        DatabaseTransaction transaction,
        long teacherPlanDiscountId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        return await GetByIdCoreAsync(
            transaction.Connection,
            transaction.Transaction,
            teacherPlanDiscountId,
            cancellationToken);
    }

    private static async Task<TeacherPlanDiscount?> GetByIdCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        long teacherPlanDiscountId,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            SELECT TeacherPlanDiscountId, TeacherPlanId, Name, DiscountType, DiscountValue,
                   UsageMode, MaxUsesPerTeacher, StartsAt, ExpiresAt, IsActive, CreatedAt
            FROM dbo.TeacherPlanDiscounts
            WHERE TeacherPlanDiscountId = @TeacherPlanDiscountId;";

        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameter(command, "@TeacherPlanDiscountId", SqlDbType.BigInt, teacherPlanDiscountId);

        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? Map(reader) : null;
    }

    public static async Task<long> InsertAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherPlanDiscount entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(entity);

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await InsertCoreAsync(connection, null, entity, cancellationToken);
    }

    public static async Task<long> InsertAsync(
        DatabaseTransaction transaction,
        TeacherPlanDiscount entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(entity);
        return await InsertCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<long> InsertCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherPlanDiscount entity,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            INSERT INTO dbo.TeacherPlanDiscounts
                (TeacherPlanId, Name, DiscountType, DiscountValue, UsageMode,
                 MaxUsesPerTeacher, StartsAt, ExpiresAt, IsActive)
            OUTPUT INSERTED.TeacherPlanDiscountId
            VALUES
                (@TeacherPlanId, @Name, @DiscountType, @DiscountValue, @UsageMode,
                 @MaxUsesPerTeacher, @StartsAt, @ExpiresAt, @IsActive);";

        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameters(command, entity);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        if (result is null || result == DBNull.Value)
        {
            throw new InvalidOperationException("Inserting the teacher plan discount did not return an ID.");
        }

        return Convert.ToInt64(result);
    }

    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        TeacherPlanDiscount entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(entity);

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);
        return await UpdateCoreAsync(connection, null, entity, cancellationToken);
    }

    public static async Task<bool> UpdateAsync(
        DatabaseTransaction transaction,
        TeacherPlanDiscount entity,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);
        ArgumentNullException.ThrowIfNull(entity);
        return await UpdateCoreAsync(transaction.Connection, transaction.Transaction, entity, cancellationToken);
    }

    private static async Task<bool> UpdateCoreAsync(
        SqlConnection connection,
        SqlTransaction? transaction,
        TeacherPlanDiscount entity,
        CancellationToken cancellationToken)
    {
        const string sql = @"
            UPDATE dbo.TeacherPlanDiscounts
            SET TeacherPlanId = @TeacherPlanId,
                Name = @Name,
                DiscountType = @DiscountType,
                DiscountValue = @DiscountValue,
                UsageMode = @UsageMode,
                MaxUsesPerTeacher = @MaxUsesPerTeacher,
                StartsAt = @StartsAt,
                ExpiresAt = @ExpiresAt,
                IsActive = @IsActive
            WHERE TeacherPlanDiscountId = @TeacherPlanDiscountId;";

        await using SqlCommand command = new SqlCommand(sql, connection, transaction);
        AddParameters(command, entity);
        AddParameter(command, "@TeacherPlanDiscountId", SqlDbType.BigInt, entity.TeacherPlanDiscountId);
        return (await command.ExecuteNonQueryAsync(cancellationToken)) > 0;
    }

    public static async Task<int> CountUsesForTeacherAsync(
        DatabaseTransaction transaction,
        long teacherPlanDiscountId,
        long teacherSpaceId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(transaction);

        const string sql = @"
            SELECT COUNT(*)
            FROM dbo.TeacherSubscriptionPayments WITH (UPDLOCK, HOLDLOCK)
            WHERE AppliedDiscountId = @TeacherPlanDiscountId
              AND TeacherSpaceIdSnapshot = @TeacherSpaceId
              AND Status IN (N'Pending', N'Confirmed');";

        await using SqlCommand command = new SqlCommand(sql, transaction.Connection, transaction.Transaction);
        AddParameter(command, "@TeacherPlanDiscountId", SqlDbType.BigInt, teacherPlanDiscountId);
        AddParameter(command, "@TeacherSpaceId", SqlDbType.BigInt, teacherSpaceId);

        object? result = await command.ExecuteScalarAsync(cancellationToken);
        return Convert.ToInt32(result);
    }

    private static TeacherPlanDiscount Map(SqlDataReader reader)
    {
        return new TeacherPlanDiscount
        {
            TeacherPlanDiscountId = reader.GetInt64(0),
            TeacherPlanId = reader.GetInt64(1),
            Name = reader.GetString(2),
            DiscountType = reader.GetString(3),
            DiscountValue = reader.GetDecimal(4),
            UsageMode = reader.GetString(5),
            MaxUsesPerTeacher = reader.IsDBNull(6) ? null : reader.GetInt32(6),
            StartsAt = reader.IsDBNull(7) ? null : reader.GetDateTime(7),
            ExpiresAt = reader.IsDBNull(8) ? null : reader.GetDateTime(8),
            IsActive = reader.GetBoolean(9),
            CreatedAt = reader.GetDateTime(10)
        };
    }

    private static void AddParameters(SqlCommand command, TeacherPlanDiscount entity)
    {
        AddParameter(command, "@TeacherPlanId", SqlDbType.BigInt, entity.TeacherPlanId);
        AddParameter(command, "@Name", SqlDbType.NVarChar, entity.Name, size: 150);
        AddParameter(command, "@DiscountType", SqlDbType.NVarChar, entity.DiscountType, size: 20);
        AddParameter(command, "@DiscountValue", SqlDbType.Decimal, entity.DiscountValue, precision: 12, scale: 2);
        AddParameter(command, "@UsageMode", SqlDbType.NVarChar, entity.UsageMode, size: 20);
        AddParameter(command, "@MaxUsesPerTeacher", SqlDbType.Int, entity.MaxUsesPerTeacher);
        AddParameter(command, "@StartsAt", SqlDbType.DateTime2, entity.StartsAt);
        AddParameter(command, "@ExpiresAt", SqlDbType.DateTime2, entity.ExpiresAt);
        AddParameter(command, "@IsActive", SqlDbType.Bit, entity.IsActive);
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
