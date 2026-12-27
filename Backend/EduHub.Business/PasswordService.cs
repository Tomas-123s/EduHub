using EduHub.Data.Models;
using Microsoft.AspNetCore.Identity;

namespace EduHub.Business;

/// <summary>
/// Hashes and verifies account passwords using ASP.NET Core Identity's password hasher.
/// Plaintext passwords are never stored.
/// </summary>
public class PasswordService
{
    private readonly PasswordHasher<UserAccount> _passwordHasher = new PasswordHasher<UserAccount>();

    /// <summary>
    /// Returns a secure hash for the supplied password.
    /// </summary>
    public string HashPassword(UserAccount account, string password)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (string.IsNullOrEmpty(password))
        {
            throw new ArgumentException("Password is required.", nameof(password));
        }

        return _passwordHasher.HashPassword(account, password);
    }

    /// <summary>
    /// Verifies a plaintext password against the stored hash.
    /// Returns Success, Failed, or SuccessRehashNeeded.
    /// </summary>
    public PasswordVerificationResult VerifyPassword(UserAccount account, string password)
    {
        ArgumentNullException.ThrowIfNull(account);

        if (string.IsNullOrEmpty(password) || string.IsNullOrWhiteSpace(account.PasswordHash))
        {
            return PasswordVerificationResult.Failed;
        }

        return _passwordHasher.VerifyHashedPassword(account, account.PasswordHash, password);
    }
}
