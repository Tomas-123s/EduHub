using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Reads and updates platform fee settings and calculates online payment splits.
/// </summary>
public class PlatformFeeService
{
    private static readonly string[] OnlineFeeTypes = { "Fixed", "Percentage" };

    private readonly AuthorizationService _authorizationService;

    public PlatformFeeService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    public Task<PlatformFeeSettings?> GetSettingsAsync(
        DatabaseConnectionFactory connectionFactory,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return PlatformFeeSettings.GetCurrentAsync(connectionFactory, cancellationToken);
    }

    public async Task<bool> UpdateSettingsAsync(
        DatabaseConnectionFactory connectionFactory,
        decimal offlineCouponUnitPrice,
        string onlineFeeType,
        decimal onlineFeeValue,
        decimal videoUploadFee,
        long configuredByPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!await _authorizationService.IsPlatformAdminAsync(
                connectionFactory,
                configuredByPersonId,
                cancellationToken: cancellationToken))
        {
            throw new UnauthorizedAccessException("Only PlatformAdmin can configure platform fees.");
        }

        if (offlineCouponUnitPrice < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(offlineCouponUnitPrice));
        }

        string cleanType = InputValidator.RequireChoice(onlineFeeType, OnlineFeeTypes, nameof(onlineFeeType));
        if (onlineFeeValue < 0 || (cleanType == "Percentage" && onlineFeeValue > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(onlineFeeValue));
        }

        if (videoUploadFee < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(videoUploadFee));
        }

        if (await Person.GetByIdAsync(connectionFactory, configuredByPersonId, cancellationToken: cancellationToken) is null)
        {
            throw new InvalidOperationException("The configuring person does not exist.");
        }

        PlatformFeeSettings settings = new PlatformFeeSettings
        {
            OfflineCouponUnitPrice = offlineCouponUnitPrice,
            OnlineFeeType = cleanType,
            OnlineFeeValue = onlineFeeValue,
            VideoUploadFee = videoUploadFee,
            UpdatedByPersonId = configuredByPersonId
        };

        return await PlatformFeeSettings.UpdateAsync(connectionFactory, settings, cancellationToken);
    }

    public static decimal CalculateOnlinePlatformFee(
        decimal coursePaymentAmount,
        string feeType,
        decimal feeValue)
    {
        if (coursePaymentAmount < 0)
        {
            throw new ArgumentOutOfRangeException(nameof(coursePaymentAmount));
        }

        string cleanType = InputValidator.RequireChoice(feeType, OnlineFeeTypes, nameof(feeType));
        if (feeValue < 0 || (cleanType == "Percentage" && feeValue > 100))
        {
            throw new ArgumentOutOfRangeException(nameof(feeValue));
        }

        decimal amount = cleanType == "Percentage"
            ? decimal.Round(coursePaymentAmount * feeValue / 100m, 2, MidpointRounding.AwayFromZero)
            : feeValue;

        if (amount > coursePaymentAmount)
        {
            throw new InvalidOperationException("The platform fee cannot exceed the student's course payment.");
        }

        return amount;
    }
}
