using Microsoft.Extensions.Caching.Memory;

namespace EduHub.Presentation.Infrastructure;

/// <summary>
/// Simple, safe in-memory caching helper for read-heavy, non-sensitive data
/// (StudyYears, TeacherSpaces browse/images, TeacherPlans).
/// Uses version numbers to invalidate whole groups of cached entries cleanly.
/// </summary>
public class AppCacheHelper
{
    private readonly IMemoryCache _cache;

    private int _spacesVersion;
    private int _plansVersion;

    public AppCacheHelper(IMemoryCache cache)
    {
        ArgumentNullException.ThrowIfNull(cache);
        _cache = cache;
    }

    public async Task<T> GetOrCreateAsync<T>(
        string key,
        TimeSpan absoluteExpiration,
        Func<Task<T>> factory)
    {
        if (_cache.TryGetValue(key, out T? cached) && cached is not null)
        {
            return cached;
        }

        T value = await factory();
        _cache.Set(key, value, new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = absoluteExpiration
        });

        return value;
    }

    public string StudyYearsKey => "study-years:all";

    public string SpacesBrowseKey(string? search, string? subject = null)
    {
        string normalizedSearch = (search ?? string.Empty).Trim().ToLowerInvariant();
        string normalizedSubject = (subject ?? string.Empty).Trim().ToLowerInvariant();
        return $"spaces:v{Volatile.Read(ref _spacesVersion)}:browse:{normalizedSubject}:{normalizedSearch}";
    }

    public string SubjectsKey => "teaching-subjects:all";

    public string SpaceImageKey(long teacherSpaceId) => $"spaces:image:{teacherSpaceId}";

    public string PlansKey => $"plans:v{Volatile.Read(ref _plansVersion)}:all";

    public void InvalidateSpaces()
    {
        Interlocked.Increment(ref _spacesVersion);
    }

    public void InvalidateSpaceImage(long teacherSpaceId)
    {
        _cache.Remove(SpaceImageKey(teacherSpaceId));
        InvalidateSpaces();
    }

    public void InvalidatePlans()
    {
        Interlocked.Increment(ref _plansVersion);
    }
}
