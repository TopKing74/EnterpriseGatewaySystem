using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Infrastructure.Settings;

namespace SupportPlatform.Infrastructure.Caching;

public class CacheService : ICacheService
{
    private readonly IMemoryCache _memoryCache;
    private readonly CacheSettings _cacheSettings;

    public CacheService(IMemoryCache memoryCache, IOptions<CacheSettings> cacheSettings)
    {
        _memoryCache = memoryCache;
        _cacheSettings = cacheSettings.Value;
    }

    public Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        _memoryCache.TryGetValue(key, out T? value);
        return Task.FromResult(value);
    }

    public Task SetAsync<T>(string key, T value, TimeSpan? expiration = null, CancellationToken cancellationToken = default)
    {
        var effectiveExpiration = expiration ?? TimeSpan.FromMinutes(_cacheSettings.DefaultExpirationMinutes);

        var cacheEntryOptions = new MemoryCacheEntryOptions
        {
            AbsoluteExpirationRelativeToNow = effectiveExpiration,
            SlidingExpiration = TimeSpan.FromMinutes(_cacheSettings.SlideExpirationMinutes)
        };

        _memoryCache.Set(key, value, cacheEntryOptions);

        return Task.CompletedTask;
    }

    public Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        _memoryCache.Remove(key);
        return Task.CompletedTask;
    }
}
