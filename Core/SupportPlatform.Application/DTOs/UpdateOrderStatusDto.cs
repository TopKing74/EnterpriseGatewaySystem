using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Application.DTOs;

public record UpdateOrderStatusDto
{
    public OrderStatus Status { get; init; }
}
