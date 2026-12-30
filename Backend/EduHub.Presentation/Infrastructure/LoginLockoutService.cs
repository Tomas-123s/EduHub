using Microsoft.Extensions.Caching.Memory;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Tracks consecutive failed login attempts per phone number (independent of IP address)
/// and temporarily locks logins after repeated failures to stop distributed brute-force attacks.
/// </summary>
public class LoginLockoutService
{
    public const int MaxFailedAttempts = 5;
    public static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    private readonly IMemoryCache _cache;
    private readonly object _sync = new();

    public LoginLockoutService(IMemoryCache cache)
    {
        ArgumentNullException.ThrowIfNull(cache);
        _cache = cache;
    }

    public bool IsLockedOut(string? phone)
    {
        string key = NormalizeKey(phone);
        if (key.Length == 0)
        {
            return false;
        }

        lock (_sync)
        {
            if (_cache.TryGetValue(GetLockKey(key), out DateTime lockedUntilUtc))
            {
                if (lockedUntilUtc > DateTime.UtcNow)
                {
                    return true;
                }

                _cache.Remove(GetLockKey(key));
            }

            return false;
        }
    }

    /// <summary>
    /// Records one failed login attempt and returns true if this failure triggered a temporary lockout.
    /// </summary>
    public bool RecordFailure(string? phone)
    {
        string key = NormalizeKey(phone);
        if (key.Length == 0)
        {
            return false;
        }

        lock (_sync)
        {
            string failKey = GetFailKey(key);
            int attempts = _cache.TryGetValue(failKey, out int current) ? current + 1 : 1;

            if (attempts >= MaxFailedAttempts)
            {
                _cache.Remove(failKey);
                _cache.Set(
                    GetLockKey(key),
                    DateTime.UtcNow.Add(LockoutDuration),
                    LockoutDuration);
                return true;
            }

            _cache.Set(failKey, attempts, LockoutDuration);
            return false;
        }
    }

    public void Reset(string? phone)
    {
        string key = NormalizeKey(phone);
        if (key.Length == 0)
        {
            return;
        }

        lock (_sync)
        {
            _cache.Remove(GetFailKey(key));
            _cache.Remove(GetLockKey(key));
        }
    }

    private static string NormalizeKey(string? phone) =>
        string.IsNullOrWhiteSpace(phone) ? string.Empty : phone.Trim().ToLowerInvariant();

    private static string GetFailKey(string normalizedPhone) => $"login_fail:{normalizedPhone}";

    private static string GetLockKey(string normalizedPhone) => $"login_lock:{normalizedPhone}";
}
