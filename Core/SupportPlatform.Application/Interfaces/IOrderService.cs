using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Interfaces;

public interface IOrderService
{
    Task<PaginatedResult<OrderDto>> GetOrdersAsync(OrderSearchQuery query, CancellationToken cancellationToken = default);

    Task<OrderDto?> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<OrderDto> CreateOrderAsync(string customerId, CreateOrderDto dto, CancellationToken cancellationToken = default);

    Task<OrderDto?> UpdateOrderStatusAsync(Guid id, UpdateOrderStatusDto dto, CancellationToken cancellationToken = default);
}
