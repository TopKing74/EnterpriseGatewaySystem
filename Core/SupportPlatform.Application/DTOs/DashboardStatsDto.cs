namespace SupportPlatform.Application.DTOs;

public record DashboardStatsDto
{
    public int TotalUsers { get; init; }

    public int ActiveUsers { get; init; }

    public int SuspendedUsers { get; init; }

    public int TotalProducts { get; init; }

    public int TotalOrders { get; init; }

    public int PendingOrders { get; init; }

    public int CompletedOrders { get; init; }

    public int CancelledOrders { get; init; }

    public decimal TotalRevenue { get; init; }

    public int TotalNotifications { get; init; }

    public int UnprocessedNotifications { get; init; }

    public int TotalCategories { get; init; }
}
