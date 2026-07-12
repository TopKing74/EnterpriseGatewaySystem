using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace SupportPlatform.API.HealthChecks;

public class ServerUptimeHealthCheck : IHealthCheck
{
    private static readonly DateTime StartedAtUtc = DateTime.UtcNow;

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        var uptime = DateTime.UtcNow - StartedAtUtc;

        var data = new Dictionary<string, object>
        {
            ["startedAtUtc"] = StartedAtUtc,
            ["uptimeSeconds"] = Math.Round(uptime.TotalSeconds, 2),
            ["machineName"] = Environment.MachineName,
            ["processorCount"] = Environment.ProcessorCount
        };

        return Task.FromResult(HealthCheckResult.Healthy("Server uptime is being tracked.", data));
    }
}
