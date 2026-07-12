using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Application.DTOs;

public record OrderSearchQuery
{
    public string? CustomerId { get; init; }

    public OrderStatus? Status { get; init; }

    public DateTime? FromDate { get; init; }

    public DateTime? ToDate { get; init; }

    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 10;
}
