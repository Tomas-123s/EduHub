using System.Security.Cryptography;
using System.Text;
using EduHub.Data;
using EduHub.Data.Models;

namespace EduHub.Business;

/// <summary>
/// Creates, validates, and consumes one-time invite links for Teacher and Assistant accounts.
/// Raw tokens are returned once when created and only their SHA-256 hash is stored in SQL Server.
/// </summary>
public class AccountInvitationService
{
    private const int TokenByteLength = 32;

    private readonly AccountService _accountService;
    private readonly SpaceMembershipService _membershipService;
    private readonly TeacherTeachingProfileService _teachingProfileService;

    public AccountInvitationService(
        AccountService accountService,
        SpaceMembershipService membershipService,
        TeacherTeachingProfileService teachingProfileService)
    {
        ArgumentNullException.ThrowIfNull(accountService);
        ArgumentNullException.ThrowIfNull(membershipService);
        ArgumentNullException.ThrowIfNull(teachingProfileService);
        _accountService = accountService;
        _membershipService = membershipService;
        _teachingProfileService = teachingProfileService;
    }

    public async Task<(string Token, DateTime ExpiresAtUtc)> CreateTeacherInviteAsync(
        DatabaseConnectionFactory connectionFactory,
        long invitedByPersonId,
        int expiryHours = 72,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        int safeHours = expiryHours is > 0 and <= 720 ? expiryHours : 72;
        string rawToken = GenerateUrlSafeToken();
        string tokenHash = HashToken(rawToken);
        DateTime expiresAtUtc = DateTime.UtcNow.AddHours(safeHours);

        await AccountInvitation.InsertAsync(
            connectionFactory,
            tokenHash,
            "Teacher",
            teacherSpaceId: null,
            invitedByPersonId,
            expiresAtUtc,
            cancellationToken);

        return (rawToken, expiresAtUtc);
    }

    public async Task<(string Token, DateTime ExpiresAtUtc)> CreateAssistantInviteAsync(
        DatabaseConnectionFactory connectionFactory,
        long teacherSpaceId,
        long invitedByPersonId,
        int expiryHours = 72,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        TeacherSpace? space = await TeacherSpace.GetByIdAsync(connectionFactory, teacherSpaceId, cancellationToken);
        if (space is null || space.Status == "Deleted")
        {
            throw new InvalidOperationException("المساحة التعليمية غير موجودة أو محذوفة.");
        }

        int safeHours = expiryHours is > 0 and <= 720 ? expiryHours : 72;
        string rawToken = GenerateUrlSafeToken();
        string tokenHash = HashToken(rawToken);
        DateTime expiresAtUtc = DateTime.UtcNow.AddHours(safeHours);

        await AccountInvitation.InsertAsync(
            connectionFactory,
            tokenHash,
            "Assistant",
            teacherSpaceId,
            invitedByPersonId,
            expiresAtUtc,
            cancellationToken);

        return (rawToken, expiresAtUtc);
    }

    public async Task<(AccountInvitation Invitation, string? TeacherSpaceName)?> ValidateAsync(
        DatabaseConnectionFactory connectionFactory,
        string rawToken,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(rawToken))
        {
            return null;
        }

        string tokenHash = HashToken(rawToken.Trim());
        AccountInvitation? invitation = await AccountInvitation.GetByTokenHashAsync(
            connectionFactory,
            tokenHash,
            cancellationToken);

        if (invitation is null || invitation.UsedAt is not null || invitation.ExpiresAt <= DateTime.UtcNow)
        {
            return null;
        }

        string? spaceName = null;
        if (invitation.TeacherSpaceId.HasValue)
        {
            TeacherSpace? space = await TeacherSpace.GetByIdAsync(
                connectionFactory,
                invitation.TeacherSpaceId.Value,
                cancellationToken);
            if (space is null || space.Status == "Deleted")
            {
                return null;
            }
            spaceName = space.Name;
        }

        return (invitation, spaceName);
    }

    public async Task<UserAccount> AcceptInviteAsync(
        DatabaseConnectionFactory connectionFactory,
        string rawToken,
        string fullName,
        string phone,
        string? email,
        string password,
        string? subjectName = null,
        IEnumerable<string>? stages = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        var validated = await ValidateAsync(connectionFactory, rawToken, cancellationToken);
        if (validated is null)
        {
            throw new InvalidOperationException("رابط الدعوة غير صالح أو منتهي الصلاحية أو مستخدم بالفعل.");
        }

        AccountInvitation invitation = validated.Value.Invitation;

        List<string> cleanStages = stages?.Distinct(StringComparer.Ordinal).ToList() ?? new List<string>();
        if (invitation.AccountType == "Teacher")
        {
            if (string.IsNullOrWhiteSpace(subjectName) || cleanStages.Count == 0)
            {
                throw new ArgumentException("يجب اختيار المادة ومرحلة دراسية واحدة على الأقل عند إنشاء حساب المعلم.");
            }
        }

        Role? assistantRole = null;
        if (invitation.AccountType == "Assistant")
        {
            assistantRole = await Role.GetByScopeAndNameAsync(
                connectionFactory,
                "TeacherSpace",
                "Assistant",
                cancellationToken);
            if (assistantRole is null || !assistantRole.IsActive)
            {
                throw new InvalidOperationException("دور المساعد (Assistant) غير مهيأ في النظام.");
            }
        }

        UserAccount account = await _accountService.RegisterAsync(
            connectionFactory,
            fullName,
            phone,
            email,
            password,
            invitation.AccountType,
            studentStudyYearId: null,
            cancellationToken);

        if (invitation.AccountType == "Teacher")
        {
            await _teachingProfileService.SaveAsync(
                connectionFactory,
                account.PersonId,
                subjectName!,
                cleanStages,
                cancellationToken);
        }

        bool marked = await AccountInvitation.MarkUsedAsync(
            connectionFactory,
            invitation.AccountInvitationId,
            account.UserAccountId,
            DateTime.UtcNow,
            cancellationToken);

        if (!marked)
        {
            throw new InvalidOperationException("رابط الدعوة تم استخدامه بالفعل.");
        }

        if (invitation.AccountType == "Assistant" && invitation.TeacherSpaceId.HasValue && assistantRole is not null)
        {
            await _membershipService.AddMemberAsync(
                connectionFactory,
                invitation.TeacherSpaceId.Value,
                account.PersonId,
                assistantRole.RoleId,
                cancellationToken);
        }

        return account;
    }

    private static string GenerateUrlSafeToken()
    {
        byte[] bytes = RandomNumberGenerator.GetBytes(TokenByteLength);
        return Convert.ToBase64String(bytes)
            .Replace('+', '-')
            .Replace('/', '_')
            .TrimEnd('=');
    }

    private static string HashToken(string rawToken)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes(rawToken));
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
