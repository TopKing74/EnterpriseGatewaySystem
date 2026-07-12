using Microsoft.Extensions.Diagnostics.HealthChecks;
using SupportPlatform.Application.Interfaces;

namespace SupportPlatform.API.HealthChecks;

public class DatabaseHealthCheck : IHealthCheck
{
    private readonly IUnitOfWork _unitOfWork;

    public DatabaseHealthCheck(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            var productCount = await _unitOfWork.Products.CountAsync(cancellationToken);

            return HealthCheckResult.Healthy("Database connection is healthy.", new Dictionary<string, object>
            {
                ["provider"] = "SqlServer",
                ["productCount"] = productCount
            });
        }
        catch (Exception ex)
        {
            return HealthCheckResult.Unhealthy("Database connection failed.", ex);
        }
    }
}
