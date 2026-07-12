using Microsoft.Extensions.Diagnostics.HealthChecks;
using SupportPlatform.Application.Interfaces;

namespace SupportPlatform.API.HealthChecks;

public class CacheHealthCheck : IHealthCheck
{
    private readonly ICacheService _cacheService;
    private static readonly string ProbeKey = $"health-probe-{Guid.NewGuid()}";

    public CacheHealthCheck(ICacheService cacheService)
    {
        _cacheService = cacheService;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            const string probeValue = "healthy";
            await _cacheService.SetAsync(ProbeKey, probeValue, TimeSpan.FromSeconds(10), cancellationToken);
            var retrieved = await _cacheService.GetAsync<string>(ProbeKey, cancellationToken);
            await _cacheService.RemoveAsync(ProbeKey, cancellationToken);

            if (retrieved == probeValue)
            {
                return HealthCheckResult.Healthy("In-memory cache is responsive.", new Dictionary<string, object>
                {
                    ["provider"] = "MemoryCache"
                });
            }

            return HealthCheckResult.Degraded("In-memory cache round-trip returned an unexpected value.");
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("In-memory cache check failed.", ex);
        }
    }
}
