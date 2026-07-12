using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;
using SupportPlatform.API.HealthChecks;

namespace SupportPlatform.API.Extensions;

public static class HealthCheckExtensions
{
    public static IServiceCollection AddSupportPlatformHealthChecks(this IServiceCollection services)
    {
        services.AddHealthChecks()
            .AddCheck<DatabaseHealthCheck>("database", failureStatus: HealthStatus.Unhealthy, tags: new[] { "database" })
            .AddCheck<CacheHealthCheck>("cache", failureStatus: HealthStatus.Degraded, tags: new[] { "cache" })
            .AddCheck<ServerUptimeHealthCheck>("server", failureStatus: HealthStatus.Unhealthy, tags: new[] { "server" });

        return services;
    }

    public static WebApplication MapSupportPlatformHealthEndpoints(this WebApplication app)
    {
        app.MapHealthChecks("/health", new HealthCheckOptions
        {
            Predicate = _ => true,
            ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
        });

        app.MapHealthChecks("/health/database", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("database"),
            ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
        });

        app.MapHealthChecks("/health/cache", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("cache"),
            ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
        });

        app.MapHealthChecks("/health/server", new HealthCheckOptions
        {
            Predicate = check => check.Tags.Contains("server"),
            ResponseWriter = HealthCheckResponseWriter.WriteResponseAsync
        });

        return app;
    }
}
