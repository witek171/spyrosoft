using EvCharging.Core.Energy;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace EvCharging.Infrastructure.CarbonIntensity;

public sealed class CachedGenerationDataSource(
    CarbonIntensityClient inner,
    IMemoryCache cache,
    IOptions<CarbonIntensityOptions> options,
    ILogger<CachedGenerationDataSource> logger) : IGenerationDataSource
{
    public async Task<IReadOnlyList<GenerationInterval>> GetGenerationAsync(
        DateTimeOffset fromUtc,
        DateTimeOffset toUtc,
        CancellationToken cancellationToken)
    {
        string key = $"generation:{fromUtc.UtcTicks}:{toUtc.UtcTicks}";
        string freshKey = key + ":fresh";
        string staleKey = key + ":stale";

        if (cache.TryGetValue(freshKey, out IReadOnlyList<GenerationInterval>? fresh) && fresh is not null)
        {
            return fresh;
        }

        try
        {
            IReadOnlyList<GenerationInterval> data = await inner.GetGenerationAsync(fromUtc, toUtc, cancellationToken);
            cache.Set(freshKey, data, TimeSpan.FromMinutes(options.Value.CacheMinutes));
            cache.Set(staleKey, data, TimeSpan.FromHours(options.Value.StaleFallbackHours));
            return data;
        }
        catch (GenerationDataUnavailableException ex)
            when (cache.TryGetValue(staleKey, out IReadOnlyList<GenerationInterval>? stale) && stale is not null)
        {
            logger.LogWarning(ex, "Carbon Intensity API unavailable, serving cached data for {Key}", key);
            return stale;
        }
    }
}
