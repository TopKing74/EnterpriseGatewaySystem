namespace SupportPlatform.Infrastructure.Settings;

public class CacheSettings
{
    public const string SectionName = "CacheSettings";

    public int DefaultExpirationMinutes { get; set; } = 10;

    public int SlideExpirationMinutes { get; set; } = 5;
}
