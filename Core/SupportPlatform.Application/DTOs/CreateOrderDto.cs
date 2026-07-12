namespace SupportPlatform.Application.DTOs;

public record CreateOrderDto
{
    public IList<CreateOrderItemDto> Items { get; init; } = [];
}
