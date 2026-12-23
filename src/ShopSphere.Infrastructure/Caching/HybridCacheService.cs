using System.Collections.Concurrent;
using System.Text.Json;
using Microsoft.Extensions.Caching.Distributed;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ShopSphere.Application.Common.Interfaces;

namespace ShopSphere.Infrastructure.Caching;

public sealed class HybridCacheService(
    IDistributedCache distributedCache,
    IMemoryCache memoryCache,
    ILogger<HybridCacheService> logger) : ICacheService
{
    private static readonly ConcurrentDictionary<string, byte> TrackedKeys = new();
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task<T?> GetAsync<T>(string key, CancellationToken cancellationToken = default)
    {
        try
        {
            var json = await distributedCache.GetStringAsync(key, cancellationToken);
            if (!string.IsNullOrEmpty(json))
                return JsonSerializer.Deserialize<T>(json, JsonOptions);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Distributed cache get failed for key {Key}; checking memory cache.", key);
        }

        return memoryCache.TryGetValue(key, out T? cached) ? cached : default;
    }

    public async Task SetAsync<T>(
        string key,
        T value,
        TimeSpan? absoluteExpiration = null,
        CancellationToken cancellationToken = default)
    {
        var ttl = absoluteExpiration ?? TimeSpan.FromMinutes(5);
        TrackedKeys[key] = 0;
        memoryCache.Set(key, value, ttl);

        try
        {
            var json = JsonSerializer.Serialize(value, JsonOptions);
            await distributedCache.SetStringAsync(key, json, new DistributedCacheEntryOptions
            {
                AbsoluteExpirationRelativeToNow = ttl
            }, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Distributed cache set failed for key {Key}; stored in memory cache.", key);
        }
    }

    public async Task RemoveAsync(string key, CancellationToken cancellationToken = default)
    {
        TrackedKeys.TryRemove(key, out _);
        memoryCache.Remove(key);

        try
        {
            await distributedCache.RemoveAsync(key, cancellationToken);
        }
        catch (Exception ex)
        {
            logger.LogDebug(ex, "Distributed cache remove failed for key {Key}.", key);
        }
    }

    public async Task RemoveByPrefixAsync(string prefix, CancellationToken cancellationToken = default)
    {
        var keysToRemove = TrackedKeys.Keys.Where(k => k.StartsWith(prefix, StringComparison.Ordinal)).ToList();
        foreach (var key in keysToRemove)
        {
            await RemoveAsync(key, cancellationToken);
        }
    }
}

