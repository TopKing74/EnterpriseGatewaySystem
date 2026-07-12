namespace SupportPlatform.Infrastructure.Settings;

public class BackgroundJobSettings
{
    public const string SectionName = "BackgroundJobSettings";

    public int IntervalSeconds { get; set; } = 30;

    public int ActivityLogRetentionDays { get; set; } = 30;

    public int NotificationBatchSize { get; set; } = 100;
}
