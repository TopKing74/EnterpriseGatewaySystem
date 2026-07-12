using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Application.DTOs;

public record OrderDto
{
    public Guid Id { get; init; }

    public string CustomerId { get; init; } = string.Empty;

    public string CustomerName { get; init; } = string.Empty;

    public DateTime OrderDate { get; init; }

    public decimal TotalAmount { get; init; }

    public OrderStatus Status { get; init; }

    public IList<OrderItemDto> OrderItems { get; init; } = [];
}
