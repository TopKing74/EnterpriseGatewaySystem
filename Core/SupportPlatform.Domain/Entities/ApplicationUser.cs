using Microsoft.AspNetCore.Identity;
using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Domain.Entities;

public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public AccountStatus AccountStatus { get; set; } = AccountStatus.Active;

    public DateTime RegistrationDate { get; set; } = DateTime.UtcNow;

    public ICollection<Order> Orders { get; set; } = [];

    public ICollection<Notification> Notifications { get; set; } = [];

    public ICollection<RefreshToken> RefreshTokens { get; set; } = [];

    public ICollection<ActivityLog> ActivityLogs { get; set; } = [];
}
