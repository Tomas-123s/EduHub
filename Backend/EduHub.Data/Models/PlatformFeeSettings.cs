using Microsoft.Data.SqlClient;
using System.Data;

namespace EduHub.Data.Models;

/// <summary>
/// Holds the three current platform usage-fee settings.
/// Individual charges keep their own snapshots so later edits do not change history.
/// </summary>
public class PlatformFeeSettings
{
    public byte PlatformFeeSettingsId { get; set; } = 1;

    public decimal? OfflineCouponUnitPrice { get; set; }

    public string? OnlineFeeType { get; set; }

    public decimal? OnlineFeeValue { get; set; }

    public decimal? VideoUploadFee { get; set; }

    public long? UpdatedByPersonId { get; set; }

    public DateTime UpdatedAt { get; set; }

    public static async Task<PlatformFeeSettings?> GetCurrentAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            SELECT PlatformFeeSettingsId, OfflineCouponUnitPrice, OnlineFeeType,
                   OnlineFeeValue, VideoUploadFee, UpdatedByPersonId, UpdatedAt
            FROM dbo.PlatformFeeSettings
            WHERE PlatformFeeSettingsId = 1;";

        await using SqlCommand command = new SqlCommand(sql, connection);
        await using SqlDataReader reader = await command.ExecuteReaderAsync(cancellationToken);
        if (!await reader.ReadAsync(cancellationToken))
        {
            return null;
        }

        return Map(reader);
    }

    public static async Task<bool> UpdateAsync(
        DatabaseConnectionFactory connectionFactory,
        PlatformFeeSettings settings,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        ArgumentNullException.ThrowIfNull(settings);

        await using SqlConnection connection = connectionFactory.CreateConnection();
        await connection.OpenAsync(cancellationToken);

        const string sql = @"
            UPDATE dbo.PlatformFeeSettings
            SET OfflineCouponUnitPrice = @OfflineCouponUnitPrice,
                OnlineFeeType = @OnlineFeeType,
                OnlineFeeValue = @OnlineFeeValue,
                VideoUploadFee = @VideoUploadFee,
                UpdatedByPersonId = @UpdatedByPersonId,
                UpdatedAt = SYSUTCDATETIME()
            WHERE PlatformFeeSettingsId = 1;";

        await using SqlCommand command = new SqlCommand(sql, connection);
        AddMoney(command, "@OfflineCouponUnitPrice", settings.OfflineCouponUnitPrice);
        AddText(command, "@OnlineFeeType", settings.OnlineFeeType, 20);
        AddMoney(command, "@OnlineFeeValue", settings.OnlineFeeValue);
        AddMoney(command, "@VideoUploadFee", settings.VideoUploadFee);
        AddParameter(command, "@UpdatedByPersonId", SqlDbType.BigInt, settings.UpdatedByPersonId);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static PlatformFeeSettings Map(SqlDataReader reader)
    {
        return new PlatformFeeSettings
        {
            PlatformFeeSettingsId = reader.GetByte(0),
            OfflineCouponUnitPrice = reader.IsDBNull(1) ? null : reader.GetDecimal(1),
            OnlineFeeType = reader.IsDBNull(2) ? null : reader.GetString(2),
            OnlineFeeValue = reader.IsDBNull(3) ? null : reader.GetDecimal(3),
            VideoUploadFee = reader.IsDBNull(4) ? null : reader.GetDecimal(4),
            UpdatedByPersonId = reader.IsDBNull(5) ? null : reader.GetInt64(5),
            UpdatedAt = reader.GetDateTime(6)
        };
    }

    private static void AddMoney(SqlCommand command, string name, decimal? value)
    {
        AddParameter(command, name, SqlDbType.Decimal, value, precision: 12, scale: 2);
    }

    private static void AddText(SqlCommand command, string name, string? value, int size)
    {
        AddParameter(command, name, SqlDbType.NVarChar, value, size: size);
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
        if (size > 0)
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
