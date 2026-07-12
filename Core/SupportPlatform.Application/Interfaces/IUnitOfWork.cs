namespace SupportPlatform.Application.Interfaces;

public interface IUnitOfWork : IAsyncDisposable
{
    IUserRepository Users { get; }

    IProductRepository Products { get; }

    ICategoryRepository Categories { get; }

    IOrderRepository Orders { get; }

    INotificationRepository Notifications { get; }

    IActivityLogRepository ActivityLogs { get; }

    IRefreshTokenRepository RefreshTokens { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
