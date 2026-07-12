using SupportPlatform.Domain.Common;

namespace SupportPlatform.Domain.Entities;

public class Notification : BaseEntity
{
    public string Message { get; set; } = string.Empty;

    public DateTime Timestamp { get; set; } = DateTime.UtcNow;

    public bool IsProcessed { get; set; }

    public string UserId { get; set; } = string.Empty;

    public ApplicationUser? User { get; set; }
}
