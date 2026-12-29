using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>Validates and stores connected payment accounts for teacher spaces.</summary>
public class TeacherPaymentAccountService
{
    private readonly AuthorizationService _authorizationService;

    public TeacherPaymentAccountService(AuthorizationService authorizationService)
    {
        ArgumentNullException.ThrowIfNull(authorizationService);
        _authorizationService = authorizationService;
    }

    public async Task<TeacherPaymentAccount?> GetAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        await EnsurePlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken);
        return await TeacherPaymentAccount.GetByTeacherSpaceIdAsync(connectionFactory, teacherSpaceId, cancellationToken);
    }

    public async Task SaveAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        string merchantAccountId,
        bool isActive,
        long actorPersonId,
        CancellationToken cancellationToken = default)
    {
        await EnsurePlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken);
        if (await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken: cancellationToken) is null)
            throw new InvalidOperationException("TeacherSpace was not found.");
        string cleanMerchantId = InputValidator.RequireText(merchantAccountId, nameof(merchantAccountId), 100);
        if (!long.TryParse(cleanMerchantId, out long parsedMerchantId) || parsedMerchantId <= 0)
            throw new ArgumentException("Paymob connected merchant ID must be a positive numeric ID.", nameof(merchantAccountId));
        await TeacherPaymentAccount.SaveAsync(connectionFactory, new TeacherPaymentAccount
        {
            TeacherSpaceId = teacherSpaceId,
            MerchantAccountId = cleanMerchantId,
            IsActive = isActive,
            UpdatedByPersonId = actorPersonId
        }, cancellationToken);
    }

    private async Task EnsurePlatformAdminAsync(
        DatabaseConnectionFactory connectionFactory,
        long actorPersonId,
        CancellationToken cancellationToken)
    {
        if (!await _authorizationService.IsPlatformAdminAsync(connectionFactory, actorPersonId, cancellationToken))
            throw new UnauthorizedAccessException("Only PlatformAdmin can configure connected payment accounts.");
    }
}
