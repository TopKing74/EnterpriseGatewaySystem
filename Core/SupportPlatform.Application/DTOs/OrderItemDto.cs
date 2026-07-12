namespace SupportPlatform.Application.DTOs;

public record OrderItemDto
{
    public Guid Id { get; init; }

    public Guid OrderId { get; init; }

    public Guid ProductId { get; init; }

    public string ProductName { get; init; } = string.Empty;

    public string ProductCode { get; init; } = string.Empty;

    public int Quantity { get; init; }

    public decimal Price { get; init; }

    public decimal LineTotal { get; init; }
}
