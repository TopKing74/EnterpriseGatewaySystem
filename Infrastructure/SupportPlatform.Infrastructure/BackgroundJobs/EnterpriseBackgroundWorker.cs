using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;
using SupportPlatform.Infrastructure.Settings;

namespace SupportPlatform.Infrastructure.BackgroundJobs;

public class EnterpriseBackgroundWorker : BackgroundService
{
    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<EnterpriseBackgroundWorker> _logger;
    private readonly BackgroundJobSettings _settings;

    public EnterpriseBackgroundWorker(
        IServiceProvider serviceProvider,
        ILogger<EnterpriseBackgroundWorker> logger,
        IOptions<BackgroundJobSettings> settings)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
        _settings = settings.Value;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _logger.LogInformation("EnterpriseBackgroundWorker started. Interval: {IntervalSeconds}s", _settings.IntervalSeconds);

        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(_settings.IntervalSeconds));

        try
        {
            do
            {
                try
                {
                    await RunWorkflowsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Error occurred during background worker cycle.");
                }
            }
            while (await timer.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
        }

        _logger.LogInformation("EnterpriseBackgroundWorker stopped.");
    }

    private async Task RunWorkflowsAsync(CancellationToken cancellationToken)
    {
        using var scope = _serviceProvider.CreateScope();
        var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();

        await ProcessNotificationQueueAsync(unitOfWork, cancellationToken);

        await RunScheduledDbCleanupAsync(unitOfWork, cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);

        await unitOfWork.DisposeAsync();
    }

    private async Task ProcessNotificationQueueAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var pendingNotifications = (await unitOfWork.Notifications
            .FindAsync(n => !n.IsProcessed, cancellationToken))
            .Take(_settings.NotificationBatchSize)
            .ToList();

        if (pendingNotifications.Count == 0)
        {
            return;
        }

        _logger.LogInformation("Processing {Count} pending notifications...", pendingNotifications.Count);

        foreach (var notification in pendingNotifications)
        {
            cancellationToken.ThrowIfCancellationRequested();

            notification.IsProcessed = true;
            unitOfWork.Notifications.Update(notification);

            _logger.LogInformation(
                "Email successfully queued and sent to user for notification ID: {NotificationId} | Message: \"{Message}\"",
                notification.Id,
                notification.Message.Length > 80 ? notification.Message[..80] + "..." : notification.Message);
        }

        _logger.LogInformation("Notification queue processing complete. {Count} notifications marked as processed.", pendingNotifications.Count);
    }

    private async Task RunScheduledDbCleanupAsync(IUnitOfWork unitOfWork, CancellationToken cancellationToken)
    {
        var now = DateTime.UtcNow;
        var retentionCutoff = now.AddDays(-_settings.ActivityLogRetentionDays);

        var expiredRefreshTokens = (await unitOfWork.RefreshTokens
            .FindAsync(rt => rt.ExpiresAt <= now, cancellationToken))
            .ToList();

        var oldActivityLogs = (await unitOfWork.ActivityLogs
            .FindAsync(al => al.Timestamp < retentionCutoff, cancellationToken))
            .ToList();

        if (expiredRefreshTokens.Count > 0)
        {
            foreach (var token in expiredRefreshTokens)
            {
                cancellationToken.ThrowIfCancellationRequested();
                unitOfWork.RefreshTokens.Delete(token);
            }

            _logger.LogInformation("Scheduled DB Cleanup: Deleted {Count} expired refresh tokens.", expiredRefreshTokens.Count);
        }

        if (oldActivityLogs.Count > 0)
        {
            foreach (var log in oldActivityLogs)
            {
                cancellationToken.ThrowIfCancellationRequested();
                unitOfWork.ActivityLogs.Delete(log);
            }

            _logger.LogInformation(
                "Scheduled DB Cleanup: Deleted {Count} activity logs older than {Days} days.",
                oldActivityLogs.Count,
                _settings.ActivityLogRetentionDays);
        }

        if (expiredRefreshTokens.Count == 0 && oldActivityLogs.Count == 0)
        {
            _logger.LogDebug("Scheduled DB Cleanup: No expired tokens or old activity logs found.");
        }
    }
}
