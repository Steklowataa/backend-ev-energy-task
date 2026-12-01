using backend.Models.Api;
using Microsoft.Extensions.Caching.Memory;

namespace backend.Services;

public sealed class CachedCarbonIntensityClient : ICarbonIntensityClient
{
    private readonly ICarbonIntensityClient _inner;
    private readonly IMemoryCache _cache;
    private readonly TimeSpan _ttl;

    public CachedCarbonIntensityClient(ICarbonIntensityClient inner, IMemoryCache cache, TimeSpan ttl)
    {
        _inner = inner;
        _cache = cache;
        _ttl = ttl;
    }

    public Task<GenerationSlot[]> GetGenerationAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default) =>
        GetOrAddAsync($"generation:{fromUtc:O}:{toUtc:O}", () => _inner.GetGenerationAsync(fromUtc, toUtc, ct));

    public Task<IntensitySlot[]> GetIntensityAsync(DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken ct = default) =>
        GetOrAddAsync($"intensity:{fromUtc:O}:{toUtc:O}", () => _inner.GetIntensityAsync(fromUtc, toUtc, ct));

    private async Task<T[]> GetOrAddAsync<T>(string key, Func<Task<T[]>> load)
    {
        if (_cache.TryGetValue(key, out T[]? cached) && cached is not null)
            return cached;

        var value = await load();
        _cache.Set(key, value, new MemoryCacheEntryOptions { AbsoluteExpirationRelativeToNow = _ttl, Size = 1 });
        return value;
    }
}