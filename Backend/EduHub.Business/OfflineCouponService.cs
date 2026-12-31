using EduHub.Data;
using EduHub.Data.Models;
using System.Security.Cryptography;
using System.Text;

namespace EduHub.Business;

/// <summary>Creates prepaid coupon orders, redeems one-time codes, and protects printable codes.</summary>
public class OfflineCouponService
{
    private const string EncryptionKeyEnvironmentVariable = "EDUHUB_COUPON_ENCRYPTION_KEY";
    private readonly AuthorizationService _authorizationService;
    private readonly PlatformFeeService _platformFeeService;

    public OfflineCouponService(AuthorizationService authorizationService, PlatformFeeService platformFeeService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        ArgumentNullException.ThrowIfNull(platformFeeService);
        _authorizationService = authorizationService;
        _platformFeeService = platformFeeService;
    }

    public static void EnsureEncryptionConfigured() => _ = GetEncryptionKey();

    public async Task<(long BatchId, decimal TotalAmount)> CreateBatchAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long teacherPersonId,
        int couponCount,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        if (couponCount is < 1 or > 5000) throw new ArgumentOutOfRangeException(nameof(couponCount));
        await EnsureSpaceOwnerOrAdminAsync(connectionFactory, teacherSpaceId, teacherPersonId, cancellationToken);

        TeacherSpace space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("TeacherSpace was not found.");
        if (space.Status != "Active") throw new InvalidOperationException("Coupons can only be purchased for an active TeacherSpace.");
        Person teacher = await Person.GetByIdAsync(connectionFactory, space.OwnerPersonId, cancellationToken: cancellationToken)
            ?? throw new InvalidOperationException("Teacher account was not found.");
        PlatformFeeSettings settings = await _platformFeeService.GetSettingsAsync(connectionFactory, cancellationToken)
            ?? throw new InvalidOperationException("Platform fee settings are not initialized.");
        decimal unitPrice = settings.OfflineCouponUnitPrice
            ?? throw new InvalidOperationException("The offline coupon price has not been configured.");

        long batchId = await OfflineAccessCoupon.CreatePendingBatchAsync(
            connectionFactory, space, teacher, couponCount, unitPrice, cancellationToken);
        return (batchId, decimal.Round(unitPrice * couponCount, 2, MidpointRounding.AwayFromZero));
    }

    /// <summary>
    /// Called only by a verified gateway callback. Creates codes and stores their hashes
    /// plus encrypted copies atomically with the purchase confirmation.
    /// </summary>
    public async Task ConfirmGatewayPurchaseAsync(
        DatabaseConnectionFactory connectionFactory,
        long batchId,
        string provider,
        string providerTransactionId,
        decimal amountPaid,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        OfflineCouponBatch batch = await OfflineCouponBatch.GetByIdAsync(connectionFactory, batchId, cancellationToken)
            ?? throw new InvalidOperationException("Coupon batch was not found.");
        if (amountPaid != batch.TotalAmountSnapshot)
            throw new InvalidOperationException("Gateway amount does not match the coupon batch total.");

        List<(byte[] Hash, byte[] Ciphertext)> codes = new List<(byte[], byte[])>(batch.CouponCount);
        for (int index = 0; index < batch.CouponCount; index++)
        {
            string code = CreateCode();
            byte[] codeBytes = Encoding.UTF8.GetBytes(code);
            codes.Add((SHA256.HashData(codeBytes), Encrypt(codeBytes)));
        }

        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        await OfflineAccessCoupon.ConfirmBatchAsync(
            transaction, batchId, provider, providerTransactionId, codes, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
    }

    public async Task<List<string>> GetAvailableCodesAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long batchId,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        await EnsureSpaceOwnerOrAdminAsync(connectionFactory, teacherSpaceId, actorPersonId, cancellationToken);
        OfflineCouponBatch batch = await OfflineCouponBatch.GetByIdAsync(connectionFactory, batchId, cancellationToken)
            ?? throw new InvalidOperationException("Coupon batch was not found.");
        if (batch.TeacherSpaceIdSnapshot != teacherSpaceId || batch.Status != "Confirmed")
            throw new UnauthorizedAccessException("Coupon batch does not belong to this TeacherSpace or is not paid.");

        List<OfflineAccessCoupon> coupons = await OfflineAccessCoupon.GetByBatchIdAsync(connectionFactory, batchId, cancellationToken);
        return coupons.Where(coupon => coupon.Status == "Available" && coupon.CouponCodeCiphertext is not null)
            .Select(coupon => Encoding.UTF8.GetString(Decrypt(coupon.CouponCodeCiphertext!)))
            .ToList();
    }

    public async Task<long> RedeemAsync(
        DatabaseConnectionFactory connectionFactory,
        string couponCode,
        long studentPersonId,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        string cleanCode = InputValidator.RequireText(couponCode, nameof(couponCode), 100);
        UserAccount account = await UserAccount.GetByPersonIdAsync(connectionFactory, studentPersonId, cancellationToken: cancellationToken)
            ?? throw new UnauthorizedAccessException("Student account was not found.");
        if (account.AccountType != "Student" || account.AccountStatus != "Active" ||
            await StudentProfile.GetByIdAsync(connectionFactory, studentPersonId, cancellationToken: cancellationToken) is null)
            throw new UnauthorizedAccessException("An active student account is required to redeem a coupon.");

        Role studentRole = await Role.GetByScopeAndNameAsync(connectionFactory, "TeacherSpace", "Student", cancellationToken)
            ?? throw new InvalidOperationException("TeacherSpace Student role is not configured.");
        if (!studentRole.IsActive) throw new InvalidOperationException("TeacherSpace Student role is inactive.");

        byte[] codeHash = SHA256.HashData(Encoding.UTF8.GetBytes(cleanCode));
        await using DatabaseTransaction transaction = await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);
        long memberId = await OfflineAccessCoupon.RedeemAsync(
            transaction, codeHash, studentPersonId, studentRole.RoleId, DateTime.UtcNow, cancellationToken);
        await transaction.CommitAsync(cancellationToken);
        return memberId;
    }

    private async Task EnsureSpaceOwnerOrAdminAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long actorPersonId,
        CancellationToken cancellationToken)
    {
        if (await _authorizationService.IsPlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken) ||
            await _authorizationService.IsSpaceOwnerAsync(connectionFactory, teacherSpaceId, actorPersonId, cancellationToken))
            return;
        throw new UnauthorizedAccessException("Only the TeacherSpace owner or PlatformAdmin can manage these coupons.");
    }

    private const string CouponCodeCharacters = "ABCDEFGHJKLMNPQRSTUVWXYZ23456789";

    private static string CreateCode() => RandomNumberGenerator.GetString(CouponCodeCharacters, 12);

    private static byte[] Encrypt(byte[] plaintext)
    {
        byte[] key = GetEncryptionKey();
        byte[] nonce = RandomNumberGenerator.GetBytes(12);
        byte[] tag = new byte[16];
        byte[] ciphertext = new byte[plaintext.Length];
        using AesGcm aes = new AesGcm(key, tag.Length);
        aes.Encrypt(nonce, plaintext, ciphertext, tag);
        return nonce.Concat(tag).Concat(ciphertext).ToArray();
    }

    private static byte[] Decrypt(byte[] encrypted)
    {
        if (encrypted.Length < 28) throw new InvalidOperationException("Stored coupon ciphertext is invalid.");
        byte[] plaintext = new byte[encrypted.Length - 28];
        using AesGcm aes = new AesGcm(GetEncryptionKey(), 16);
        aes.Decrypt(encrypted.AsSpan(0, 12), encrypted.AsSpan(28), encrypted.AsSpan(12, 16), plaintext);
        return plaintext;
    }

    private static byte[] GetEncryptionKey()
    {
        string? configuredKey = Environment.GetEnvironmentVariable(EncryptionKeyEnvironmentVariable);
        if (string.IsNullOrWhiteSpace(configuredKey))
            throw new InvalidOperationException($"Set {EncryptionKeyEnvironmentVariable} to a base64-encoded 32-byte key before handling coupon codes.");
        try
        {
            byte[] key = Convert.FromBase64String(configuredKey);
            if (key.Length != 32) throw new InvalidOperationException();
            return key;
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException($"{EncryptionKeyEnvironmentVariable} must be valid base64.", exception);
        }
    }
}
