using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using UrlShortener.Core.Interfaces.Services;

namespace UrlShortener.Caching
{
    internal class RedisCacheService(IDistributedCache cache, ILogger<RedisCacheService> logger) : ICacheService
    {
        public async Task<T?> GetAsync<T>(string key)
        {
            try
            {
                string? json = await cache.GetStringAsync(key);

                if (json is null)
                {
                    return default;
                }

                return JsonSerializer.Deserialize<T>(json);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Cache get failed for key {Key}", key);
                return default;
            }
        }

        public async Task SetAsync<T>(string key, T value, TimeSpan expiry)
        {
            try
            {
                string json = JsonSerializer.Serialize(value);

                await cache.SetStringAsync(key, json, new DistributedCacheEntryOptions
                {
                    AbsoluteExpirationRelativeToNow = expiry
                });
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Cache set failed for key {Key}", key);
            }
        }

        public async Task RemoveAsync(string key)
        {
            try
            {
                await cache.RemoveAsync(key);
            }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Cache remove failed for key {Key}", key);
            }
        }
    }
}