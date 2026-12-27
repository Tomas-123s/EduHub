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
    public UserAccount Register(
        DatabaseConnectionFactory connectionFactory,
        string fullName,
        string phone,
        string? email,
        string password,
        string accountType,
        byte? studentStudyYearId = null)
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

        if (UserAccount.GetByLoginPhone(connectionFactory, cleanPhone) is not null)
        {
            throw new InvalidOperationException("An account with this login phone already exists.");
        }

        if (normalizedEmail is not null &&
            UserAccount.GetByNormalizedEmail(connectionFactory, normalizedEmail) is not null)
        {
            throw new InvalidOperationException("An account with this email already exists.");
        }

        long personId = Person.Insert(connectionFactory, cleanFullName, cleanPhone, normalizedEmail);

        PasswordService passwordService = _passwordService;
        UserAccount accountForHash = new UserAccount
        {
            PersonId = personId,
            LoginPhone = cleanPhone,
            NormalizedEmail = normalizedEmail,
            AccountType = cleanAccountType
        };

        string passwordHash = passwordService.HashPassword(accountForHash, password);
        long userAccountId = UserAccount.Insert(
            connectionFactory,
            personId,
            cleanPhone,
            normalizedEmail,
            passwordHash,
            cleanAccountType);

        bool profileCreated = cleanAccountType switch
        {
            "Teacher" => TeacherProfile.Insert(connectionFactory, new TeacherProfile { PersonId = personId }),
            "Assistant" => AssistantProfile.Insert(connectionFactory, new AssistantProfile { PersonId = personId }),
            "Student" => StudentProfile.Insert(
                connectionFactory,
                new StudentProfile
                {
                    PersonId = personId,
                    CurrentStudyYearId = studentStudyYearId!.Value
                }),
            _ => false
        };

        if (!profileCreated)
        {
            throw new InvalidOperationException("The account profile could not be created.");
        }

        accountForHash.UserAccountId = userAccountId;
        accountForHash.PasswordHash = passwordHash;
        accountForHash.AccountStatus = "Active";
        return accountForHash;
    }

    public UserAccount? GetAccountByPersonId(DatabaseConnectionFactory connectionFactory, long personId)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);
        return UserAccount.GetByPersonId(connectionFactory, personId);
    }

    public UserAccount? GetAccountByPhone(DatabaseConnectionFactory connectionFactory, string phone)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(phone))
        {
            return null;
        }

        return UserAccount.GetByLoginPhone(connectionFactory, phone.Trim());
    }

    /// <summary>
    /// Updates the common person details with the same validation used at registration.
    /// </summary>
    public bool UpdatePerson(
        DatabaseConnectionFactory connectionFactory,
        long personId,
        string fullName,
        string phone,
        string? email)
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

        if (Person.GetById(connectionFactory, personId) is null)
        {
            return false;
        }

        return Person.Update(
            connectionFactory,
            new Person
            {
                PersonId = personId,
                FullName = cleanFullName,
                Phone = cleanPhone,
                Email = normalizedEmail
            });
    }

    /// <summary>
    /// Changes an account status. Physical account deletion is not supported.
    /// </summary>
    public bool ChangeStatus(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string newStatus)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (!AllowedAccountStatuses.Contains(newStatus))
        {
            throw new ArgumentException(
                "Account status must be Pending, Active, Suspended, or Disabled.",
                nameof(newStatus));
        }

        if (UserAccount.GetById(connectionFactory, userAccountId) is null)
        {
            return false;
        }

        return UserAccount.UpdateStatus(connectionFactory, userAccountId, newStatus);
    }

    /// <summary>
    /// Verifies the current password and stores a new password hash.
    /// </summary>
    public bool ChangePassword(
        DatabaseConnectionFactory connectionFactory,
        long userAccountId,
        string currentPassword,
        string newPassword)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrEmpty(currentPassword) || string.IsNullOrEmpty(newPassword))
        {
            throw new ArgumentException("Current and new passwords are required.");
        }

        UserAccount? account = UserAccount.GetById(connectionFactory, userAccountId);
        if (account is null)
        {
            return false;
        }

        if (_passwordService.VerifyPassword(account, currentPassword) == PasswordVerificationResult.Failed)
        {
            throw new InvalidOperationException("The current password is incorrect.");
        }

        string newHash = _passwordService.HashPassword(account, newPassword);
        return UserAccount.UpdatePasswordHash(connectionFactory, userAccountId, newHash);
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
