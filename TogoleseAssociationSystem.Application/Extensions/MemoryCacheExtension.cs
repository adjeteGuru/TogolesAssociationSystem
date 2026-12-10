using Microsoft.Extensions.Caching.Memory;

namespace TogoleseSolidarity.Application.Extensions;

public static class MemoryCacheExtension
{
    public static T? GetCache<T>(this IMemoryCache memoryCache, string key)
    {
        memoryCache.TryGetValue(key, out T? cacheEntry);
        return cacheEntry;
    }


    public static void SetCache<T>(this IMemoryCache memoryCache, string key, T value, TimeSpan? absoluteExpirationRelativeToNow = null)
    {
        var cacheEntryOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = absoluteExpirationRelativeToNow ?? TimeSpan.FromMinutes(2) // Default to 2 minutes if not specified
        };
        memoryCache.Set(key, value, cacheEntryOptions);
    }
}


