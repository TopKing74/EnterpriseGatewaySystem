using SupportPlatform.Domain.Common;
using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Domain.Entities;

public class Order : BaseEntity
{
    public string CustomerId { get; set; } = string.Empty;

    public ApplicationUser? Customer { get; set; }

    public DateTime OrderDate { get; set; } = DateTime.UtcNow;

    public decimal TotalAmount { get; set; }

    public OrderStatus Status { get; set; } = OrderStatus.Pending;

    public ICollection<OrderItem> OrderItems { get; set; } = [];
}
