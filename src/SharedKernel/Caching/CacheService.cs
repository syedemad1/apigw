using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using System.Text.Json;

namespace ApiGw.SharedKernel.Caching
{
    public class CacheService : ICacheService
    {
        private readonly IDistributedCache? _distributedCache;
        private readonly TimeSpan _cacheExpirationTime;

        public CacheService(IDistributedCache? distributedCache)
        {
            _distributedCache = distributedCache;
            _cacheExpirationTime = TimeSpan.FromMinutes(10);
        }

        public async Task<T?> GetAsync<T>(string cacheKey, CancellationToken cancellationToken = default)
            where T : class
        {
            // Try to get the value from Redis (distributed cache)
            if (_distributedCache != null)
            {
                string? cachedValue = await _distributedCache.GetStringAsync(cacheKey, cancellationToken);
                if (!string.IsNullOrEmpty(cachedValue))
                {
                    return JsonSerializer.Deserialize<T>(cachedValue);
                }
            }


            return null; // Cache miss
        }

        public async Task SetAsync<T>(string cacheKey, T value, CancellationToken cancellationToken = default)
            where T : class
        {
            string cacheValue = JsonSerializer.Serialize(value);

            // Save to Redis (distributed cache) if available
            if (_distributedCache != null)
            {
                await _distributedCache.SetStringAsync(cacheKey, cacheValue, cancellationToken);
            }
        }
        public async Task SetAsync<T>(string cacheKey, T value, int expiryMinutes, CancellationToken cancellationToken = default)
            where T : class
        {
            string cacheValue = JsonSerializer.Serialize(value);

            // Save to Redis (distributed cache) if available
            if (_distributedCache != null)
            {
                DistributedCacheEntryOptions dOptions = new DistributedCacheEntryOptions { AbsoluteExpiration = DateTimeOffset.Now.AddMinutes(expiryMinutes) };
                await _distributedCache.SetStringAsync(cacheKey, cacheValue, dOptions, cancellationToken);
            }
        }
    }
}
