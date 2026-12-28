using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Text;
using EduHub.Data.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Creates signed JWT bearer tokens for authenticated EduHub users.
/// </summary>
public class JwtTokenService
{
    private readonly JwtSettings _settings;

    public JwtTokenService(IOptions<JwtSettings> options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _settings = options.Value;
    }

    public (string Token, DateTime ExpiresAtUtc) CreateToken(
        UserAccount account,
        IReadOnlyList<Role> globalRoles)
    {
        ArgumentNullException.ThrowIfNull(account);
        ArgumentNullException.ThrowIfNull(globalRoles);

        if (string.IsNullOrWhiteSpace(_settings.SigningKey) || _settings.SigningKey.Length < 32)
        {
            throw new InvalidOperationException(
                "Jwt:SigningKey must be configured with at least 32 characters using User Secrets or environment variables.");
        }

        int expiryMinutes = _settings.ExpiryMinutes > 0 ? _settings.ExpiryMinutes : 120;
        DateTime expiresAtUtc = DateTime.UtcNow.AddMinutes(expiryMinutes);

        List<Claim> claims = new List<Claim>
        {
            new Claim(JwtRegisteredClaimNames.Sub, account.UserAccountId.ToString()),
            new Claim("person_id", account.PersonId.ToString()),
            new Claim("account_type", account.AccountType),
            new Claim("login_phone", account.LoginPhone),
            new Claim(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
        };

        foreach (Role role in globalRoles)
        {
            if (role.IsActive && role.Scope == "Global")
            {
                claims.Add(new Claim(ClaimTypes.Role, role.Name));
            }
        }

        SymmetricSecurityKey key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_settings.SigningKey));
        SigningCredentials credentials = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);

        JwtSecurityToken token = new JwtSecurityToken(
            issuer: _settings.Issuer,
            audience: _settings.Audience,
            claims: claims,
            notBefore: DateTime.UtcNow,
            expires: expiresAtUtc,
            signingCredentials: credentials);

        string encodedToken = new JwtSecurityTokenHandler().WriteToken(token);
        return (encodedToken, expiresAtUtc);
    }
}
