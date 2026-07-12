using Microsoft.EntityFrameworkCore;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Infrastructure.Services;

public class AdminDashboardService : IAdminDashboardService
{
    private readonly IUnitOfWork _unitOfWork;

    public AdminDashboardService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<DashboardStatsDto> GetDashboardStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var usersQuery = _unitOfWork.Users.GetQueryable();
        var totalUsers = await usersQuery.CountAsync(cancellationToken);
        var activeUsers = await usersQuery.CountAsync(u => u.AccountStatus == AccountStatus.Active, cancellationToken);
        var suspendedUsers = await usersQuery.CountAsync(u => u.AccountStatus == AccountStatus.Suspended, cancellationToken);

        var totalProducts = await _unitOfWork.Products.GetQueryable().CountAsync(cancellationToken);
        var totalCategories = await _unitOfWork.Categories.GetQueryable().CountAsync(cancellationToken);

        var ordersQuery = _unitOfWork.Orders.GetQueryable();
        var totalOrders = await ordersQuery.CountAsync(cancellationToken);
        var pendingOrders = await ordersQuery.CountAsync(o => o.Status == OrderStatus.Pending, cancellationToken);
        var completedOrders = await ordersQuery.CountAsync(o => o.Status == OrderStatus.Completed, cancellationToken);
        var cancelledOrders = await ordersQuery.CountAsync(o => o.Status == OrderStatus.Cancelled, cancellationToken);
        var totalRevenue = await ordersQuery
            .Where(o => o.Status == OrderStatus.Completed)
            .SumAsync(o => o.TotalAmount, cancellationToken);

        var notificationsQuery = _unitOfWork.Notifications.GetQueryable();
        var totalNotifications = await notificationsQuery.CountAsync(cancellationToken);
        var unprocessedNotifications = await notificationsQuery.CountAsync(n => !n.IsProcessed, cancellationToken);

        return new DashboardStatsDto
        {
            TotalUsers = totalUsers,
            ActiveUsers = activeUsers,
            SuspendedUsers = suspendedUsers,
            TotalProducts = totalProducts,
            TotalCategories = totalCategories,
            TotalOrders = totalOrders,
            PendingOrders = pendingOrders,
            CompletedOrders = completedOrders,
            CancelledOrders = cancelledOrders,
            TotalRevenue = totalRevenue,
            TotalNotifications = totalNotifications,
            UnprocessedNotifications = unprocessedNotifications
        };
    }

    public async Task<ApiUsageStatsDto> GetApiUsageStatisticsAsync(CancellationToken cancellationToken = default)
    {
        var logsQuery = _unitOfWork.ActivityLogs.GetQueryable();

        var totalRequests = await logsQuery.CountAsync(cancellationToken);

        if (totalRequests == 0)
        {
            return new ApiUsageStatsDto
            {
                TotalRequests = 0,
                SuccessfulRequests = 0,
                FailedRequests = 0,
                FailureRate = 0,
                AverageResponseTimeMs = 0,
                MaxResponseTimeMs = 0,
                MinResponseTimeMs = 0,
                TopEndpoints = [],
                HttpMethodBreakdown = [],
                StatusCodeBreakdown = []
            };
        }

        var successfulRequests = await logsQuery.CountAsync(l => l.StatusCode < 400, cancellationToken);
        var failedRequests = await logsQuery.CountAsync(l => l.StatusCode >= 400, cancellationToken);

        var responseTimeStats = await logsQuery
            .GroupBy(_ => 1)
            .Select(g => new
            {
                Average = g.Average(l => (double)l.ResponseTimeMs),
                Max = g.Max(l => (double)l.ResponseTimeMs),
                Min = g.Min(l => (double)l.ResponseTimeMs)
            })
            .FirstOrDefaultAsync(cancellationToken);

        var topEndpoints = await logsQuery
            .GroupBy(l => new { l.Path, l.HttpMethod })
            .Select(g => new EndpointStatDto
            {
                Path = g.Key.Path,
                HttpMethod = g.Key.HttpMethod,
                RequestCount = g.Count(),
                AverageResponseTimeMs = g.Average(l => (double)l.ResponseTimeMs),
                FailureRate = g.Count(l => l.StatusCode >= 400) * 100.0 / g.Count()
            })
            .OrderByDescending(e => e.RequestCount)
            .Take(10)
            .ToListAsync(cancellationToken);

        var httpMethodBreakdown = await logsQuery
            .GroupBy(l => l.HttpMethod)
            .Select(g => new HttpMethodStatDto
            {
                HttpMethod = g.Key,
                RequestCount = g.Count(),
                AverageResponseTimeMs = g.Average(l => (double)l.ResponseTimeMs)
            })
            .OrderByDescending(m => m.RequestCount)
            .ToListAsync(cancellationToken);

        var statusCodeBreakdown = await logsQuery
            .GroupBy(l => l.StatusCode)
            .Select(g => new StatusCodeStatDto
            {
                StatusCode = g.Key,
                RequestCount = g.Count(),
                Percentage = g.Count() * 100.0 / totalRequests
            })
            .OrderByDescending(s => s.RequestCount)
            .ToListAsync(cancellationToken);

        return new ApiUsageStatsDto
        {
            TotalRequests = totalRequests,
            SuccessfulRequests = successfulRequests,
            FailedRequests = failedRequests,
            FailureRate = failedRequests * 100.0 / totalRequests,
            AverageResponseTimeMs = responseTimeStats?.Average ?? 0,
            MaxResponseTimeMs = responseTimeStats?.Max ?? 0,
            MinResponseTimeMs = responseTimeStats?.Min ?? 0,
            TopEndpoints = topEndpoints,
            HttpMethodBreakdown = httpMethodBreakdown,
            StatusCodeBreakdown = statusCodeBreakdown
        };
    }

    public async Task<IList<ActivityLogDto>> GetRecentActivityLogsAsync(int count, CancellationToken cancellationToken = default)
    {
        if (count < 1)
            count = 10;
        if (count > 500)
            count = 500;

        var logs = await _unitOfWork.ActivityLogs
            .GetQueryable()
            .OrderByDescending(l => l.Timestamp)
            .Take(count)
            .ToListAsync(cancellationToken);

        return logs.Select(l => new ActivityLogDto
        {
            Id = l.Id,
            HttpMethod = l.HttpMethod,
            Path = l.Path,
            StatusCode = l.StatusCode,
            ResponseTimeMs = l.ResponseTimeMs,
            Timestamp = l.Timestamp,
            UserEmail = l.UserEmail,
            UserId = l.UserId ?? string.Empty
        }).ToList();
    }
}
