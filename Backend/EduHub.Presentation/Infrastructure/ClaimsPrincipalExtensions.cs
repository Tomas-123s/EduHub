using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Helpers for reading EduHub user claims from the authenticated HttpContext.User.
/// </summary>
public static class ClaimsPrincipalExtensions
{
    public static long GetUserAccountId(this ClaimsPrincipal user)
    {
        string? value = user.FindFirstValue(JwtRegisteredClaimNames.Sub)
                        ?? user.FindFirstValue(ClaimTypes.NameIdentifier);
        if (!long.TryParse(value, out long userAccountId))
        {
            throw new UnauthorizedAccessException("Authenticated user account identifier is missing.");
        }

        return userAccountId;
    }

    public static long GetPersonId(this ClaimsPrincipal user)
    {
        string? value = user.FindFirstValue("person_id");
        if (!long.TryParse(value, out long personId))
        {
            throw new UnauthorizedAccessException("Authenticated person identifier is missing.");
        }

        return personId;
    }

    public static string GetAccountType(this ClaimsPrincipal user)
    {
        return user.FindFirstValue("account_type")
               ?? throw new UnauthorizedAccessException("Authenticated account type is missing.");
    }

    public static bool IsPlatformAdmin(this ClaimsPrincipal user)
    {
        return user.IsInRole("PlatformAdmin");
    }
}
