using EduHub.Data;
using EduHub.Data.Models;
using Microsoft.AspNetCore.Identity;

namespace EduHub.Business;

/// <summary>
/// Checks login credentials and account status, then records a successful login time.
/// </summary>
public class AuthenticationService
{
    private readonly PasswordService _passwordService;

    public AuthenticationService(PasswordService passwordService)
    {
        ArgumentNullException.ThrowIfNull(passwordService);
        _passwordService = passwordService;
    }

    /// <summary>
    /// Returns the account when the phone, password, and Active status are valid.
    /// Returns null for any failed login, without revealing which check failed.
    /// </summary>
    public UserAccount? Login(
        DatabaseConnectionFactory connectionFactory,
        string loginPhone,
        string password)
    {
        ArgumentNullException.ThrowIfNull(connectionFactory);

        if (string.IsNullOrWhiteSpace(loginPhone) || string.IsNullOrEmpty(password))
        {
            return null;
        }

        string normalizedPhone = loginPhone.Trim();
        UserAccount? account = UserAccount.GetByLoginPhone(connectionFactory, normalizedPhone);
        if (account is null)
        {
            return null;
        }

        if (!string.Equals(account.AccountStatus, "Active", StringComparison.Ordinal))
        {
            return null;
        }

        PasswordVerificationResult verificationResult = _passwordService.VerifyPassword(account, password);
        if (verificationResult == PasswordVerificationResult.Failed)
        {
            return null;
        }

        if (!UserAccount.UpdateLastLogin(connectionFactory, account.UserAccountId))
        {
            throw new InvalidOperationException("The account existed but its last login time could not be updated.");
        }

        // Read the account again so LastLoginAt reflects the value stored by SQL Server.
        return UserAccount.GetByLoginPhone(connectionFactory, normalizedPhone) ?? account;
    }
}
