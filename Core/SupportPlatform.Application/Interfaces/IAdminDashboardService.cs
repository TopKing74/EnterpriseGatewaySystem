using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Interfaces;

public interface IAdminDashboardService
{
    Task<DashboardStatsDto> GetDashboardStatisticsAsync(CancellationToken cancellationToken = default);

    Task<ApiUsageStatsDto> GetApiUsageStatisticsAsync(CancellationToken cancellationToken = default);

    Task<IList<ActivityLogDto>> GetRecentActivityLogsAsync(int count, CancellationToken cancellationToken = default);
}
