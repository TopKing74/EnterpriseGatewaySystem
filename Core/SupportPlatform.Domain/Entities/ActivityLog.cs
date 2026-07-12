using SupportPlatform.Domain.Common;

namespace SupportPlatform.Domain.Entities;

public class ActivityLog : BaseEntity
{
    public string HttpMethod { get; set; } = string.Empty;

    public string Path { get; set; } = string.Empty;

    public int StatusCode { get; set; }

    public long ResponseTimeMs { get; set; }

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public string UserEmail { get; set; } = string.Empty;

    public string? UserId { get; set; }

    public ApplicationUser? User { get; set; }
}
