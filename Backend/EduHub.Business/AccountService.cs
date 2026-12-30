using EduHub.Data;
using EduHub.Data.Models;
using Microsoft.AspNetCore.Identity;

namespace EduHub.Business;

/// <summary>
/// Handles account registration, profile data, status, and password changes.
/// </summary>
public class AccountService
{
    private static readonly string[] AllowedAccountTypes = { "Teacher", "Student", "Assistant" };
    private static readonly string[] AllowedAccountStatuses = { "Pending", "Active", "Suspended", "Disabled" };

    private readonly PasswordService _passwordService;

    public AccountService(PasswordService passwordService)
    {
        ArgumentNullException.ThrowIfNull(passwordService);
        _passwordService = passwordService;
    }

    /// <summary>
    /// Validates and registers a person, login account, and matching profile.
    /// A study year is required only for Student accounts.
    /// </summary>
    public async Task<UserAccount> RegisterAsync(
        DatabaseConnectionFactory connectionFactory,
        string fullName,
        string phone,
        string? email,
        string password,
        string accountType,
        byte? studentStudyYearId = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanFullName = fullName?.Trim() ?? string.Empty;
        string cleanPhone = phone?.Trim() ?? string.Empty;
        string? normalizedEmail = NormalizeEmail(email);
        string cleanAccountType = accountType?.Trim() ?? string.Empty;

        if (cleanFullName.Length == 0 || cleanFullName.Length > 200)
        {
            throw new ArgumentException("Full name is required and must be 200 characters or fewer.", nameof(fullName));
        }

        if (cleanPhone.Length == 0 || cleanPhone.Length > 32)
        {
            throw new ArgumentException("Phone is required and must be 32 characters or fewer.", nameof(phone));
        }

        if (normalizedEmail is not null && !IsValidEmail(normalizedEmail))
        {
            throw new ArgumentException("Email format is invalid.", nameof(email));
        }

        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Password is required.", nameof(password));
        }

        if (!AllowedAccountTypes.Contains(cleanAccountType))
        {
            throw new ArgumentException(
                "Account type must be Teacher, Student, or Assistant.",
                nameof(accountType));
        }

        if (cleanAccountType == "Student")
        {
            if (studentStudyYearId is null || studentStudyYearId < 1 || studentStudyYearId > 12)
            {
                throw new ArgumentException(
                    "A Student account requires a study year between 1 and 12.",
                    nameof(studentStudyYearId));
            }
        }
        else if (studentStudyYearId is not null)
        {
            throw new ArgumentException(
                "A study year can only be supplied for a Student account.",
                nameof(studentStudyYearId));
        }

        try
        {
            await using DatabaseTransaction transaction =
                await DatabaseTransaction.BeginAsync(connectionFactory, cancellationToken);

            if (await UserAccount.GetByLoginPhoneAsync(transaction, cleanPhone, cancellationToken: cancellationToken) is not null)
            {
                throw new InvalidOperationException("An account with this login phone already exists.");
            }

            if (normalizedEmail is not null &&
                await UserAccount.GetByNormalizedEmailAsync(transaction, normalizedEmail, cancellationToken: cancellationToken) is not null)
            {
                throw new InvalidOperationException("An account with this email already exists.");
            }

            long personId = await Person.InsertAsync(
                transaction,
                cleanFullName,
                cleanPhone,
                normalizedEmail,
                cancellationToken: cancellationToken);

            PasswordService passwordService = _passwordService;
            UserAccount accountForHash = new UserAccount
            {
                PersonId = personId,
                LoginPhone = cleanPhone,
                NormalizedEmail = normalizedEmail,
                AccountType = cleanAccountType
            };

            string passwordHash = passwordService.HashPassword(accountForHash, password);
            long userAccountId = await UserAccount.InsertAsync(
                transaction,
                personId,
                cleanPhone,
                normalizedEmail,
                passwordHash,
                cleanAccountType,
                cancellationToken: cancellationToken);

            bool profileCreated = cleanAccountType switch
            {
                "Teacher" => await TeacherProfile.InsertAsync(
                    transaction,
                    new TeacherProfile { PersonId = personId },
                    cancellationToken: cancellationToken),
                "Assistant" => await AssistantProfile.InsertAsync(
                    transaction,
                    new AssistantProfile { PersonId = personId },
                    cancellationToken: cancellationToken),
                "Student" => await StudentProfile.InsertAsync(
                    transaction,
                    new StudentProfile
                    {
                        PersonId = personId,
                        CurrentStudyYearId = studentStudyYearId!.Value
                    },
                    cancellationToken: cancellationToken),
                _ => false
            };

            if (!profileCreated)
            {
                throw new InvalidOperationException("The account profile could not be created.");
            }

            await transaction.CommitAsync(cancellationToken);

            accountForHash.UserAccountId = userAccountId;
            accountForHash.PasswordHash = passwordHash;
            accountForHash.AccountStatus = "Active";
            return accountForHash;
        }
        catch (Exception exception) when (SqlErrorHelper.IsUniqueViolation(exception))
        {
            throw new InvalidOperationException(
                "An account with this phone number or email already exists.",
                exception);
        }
    }

    public async Task<UserAccount?> GetAccountByPersonIdAsync(DatabaseConnectionFactory connectionFactory, long personId, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return await UserAccount.GetByPersonIdAsync(connectionFactory, personId, cancellationToken: cancellationToken);
    }

    public async Task<UserAccount?> GetAccountByPhoneAsync(DatabaseConnectionFactory connectionFactory, string phone, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        return await UserAccount.GetByLoginPhoneAsync(connectionFactory, phone.Trim(), cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Updates the common person details with the same validation used at registration.
    /// </summary>
    public async Task<bool> UpdatePersonAsync(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        string fullName,
        string phone,
        string? email,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        string cleanFullName = fullName?.Trim() ?? string.Empty;
        string cleanPhone = phone?.Trim() ?? string.Empty;
        string? normalizedEmail = NormalizeEmail(email);

        if (cleanFullName.Length == 0 || cleanFullName.Length > 200)
        {
            throw new ArgumentException("Full name is required and must be 200 characters or fewer.", nameof(fullName));
        }

        if (cleanPhone.Length == 0 || cleanPhone.Length > 32)
        {
            throw new ArgumentException("Phone is required and must be 32 characters or fewer.", nameof(phone));
        }

        if (normalizedEmail is not null && !IsValidEmail(normalizedEmail))
        {
            throw new ArgumentException("Email format is invalid.", nameof(email));
        }

        if (await Person.GetByIdAsync(connectionFactory, personId, cancellationToken: cancellationToken) is null)
        {
            return false;
        }

        return await Person.UpdateAsync(
            connectionFactory,
            new Person
            {
                PersonId = personId,
                FullName = cleanFullName,
                Phone = cleanPhone,
                Email = normalizedEmail
            }, cancellationToken: cancellationToken);
    }

    public async Task<bool> UpdatePersonNameAsync(DatabaseConnectionFactory connectionFactory, long personId, string fullName, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        string cleanFullName = InputValidator.RequireText(fullName, nameof(fullName), 200);
        return await Person.UpdateNameAsync(connectionFactory, personId, cleanFullName, cancellationToken);
    }

    /// <summary>
    /// Changes an account status. Physical account deletion is not supported.
    /// </summary>
    public async Task<bool> ChangeStatusAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string newStatus,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!AllowedAccountStatuses.Contains(newStatus))
        {
            throw new ArgumentException(
                "Account status must be Pending, Active, Suspended, or Disabled.",
                nameof(newStatus));
        }

        if (await UserAccount.GetByIdAsync(connectionFactory, userAccountId, cancellationToken: cancellationToken) is null)
        {
            return false;
        }

        return await UserAccount.UpdateStatusAsync(connectionFactory, userAccountId, newStatus, cancellationToken: cancellationToken);
    }

    /// <summary>
    /// Verifies the current password and stores a new password hash.
    /// </summary>
    public async Task<bool> ChangePasswordAsync(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
        {
            throw new ArgumentException("Current and new passwords are required.");
        }

        UserAccount? account = await UserAccount.GetByIdAsync(connectionFactory, userAccountId, cancellationToken: cancellationToken);
        if (account is null)
        {
            return false;
        }

        if (_passwordService.VerifyPassword(account, currentPassword) == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("The current password is incorrect.");
        }

        string newHash = _passwordService.HashPassword(account, newPassword);
        return await UserAccount.UpdatePasswordHashAsync(connectionFactory, userAccountId, newHash, cancellationToken: cancellationToken);
    }

    private static string? NormalizeEmail(string? email)
    {
        if (string.IsNullOrWhiteSpace(email))
        {
            return null;
        }

        string normalized = email.Trim().ToLowerInvariant();
        if (normalized.Length > 320)
        {
            throw new ArgumentException("Email must be 320 characters or fewer.", nameof(email));
        }

        return normalized;
    }

    private static bool IsValidEmail(string email)
    {
        if (email.Any(char.IsWhiteSpace))
        {
            return false;
        }

        int atIndex = email.IndexOf('@');
        return atIndex > 0 && atIndex == email.LastIndexOf('@') && atIndex < email.Length - 1;
    }
}
