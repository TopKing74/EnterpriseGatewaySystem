namespace SupportPlatform.Application.DTOs;

public record UpdateProductDto
{
    public string Name { get; init; } = string.Empty;

    public string Code { get; init; } = string.Empty;

    public decimal? Price { get; init; }

    public int? StockQuantity { get; init; }

    public Guid? CategoryId { get; init; }
}
