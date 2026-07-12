namespace SupportPlatform.Application.DTOs;

public record CreateOrderItemDto
{
    public Guid ProductId { get; init; }

    public int Quantity { get; init; }
}
