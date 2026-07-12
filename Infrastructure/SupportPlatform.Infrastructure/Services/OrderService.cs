using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;
using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Infrastructure.Services;

public class OrderService : IOrderService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public OrderService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PaginatedResult<OrderDto>> GetOrdersAsync(OrderSearchQuery query, CancellationToken cancellationToken = default)
    {
        var pageNumber = query.PageNumber < 1 ? 1 : query.PageNumber;
        var pageSize = query.PageSize < 1 ? 10 : query.PageSize;
        if (pageSize > 100)
            pageSize = 100;

        var ordersQuery = _unitOfWork.Orders
            .GetQueryable()
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.CustomerId))
        {
            ordersQuery = ordersQuery.Where(o => o.CustomerId == query.CustomerId);
        }

        if (query.Status.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.Status == query.Status.Value);
        }

        if (query.FromDate.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.OrderDate >= query.FromDate.Value);
        }

        if (query.ToDate.HasValue)
        {
            ordersQuery = ordersQuery.Where(o => o.OrderDate <= query.ToDate.Value);
        }

        ordersQuery = ordersQuery.OrderByDescending(o => o.OrderDate);

        var totalCount = await ordersQuery.CountAsync(cancellationToken);

        var orders = await ordersQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var orderDtos = _mapper.Map<IEnumerable<OrderDto>>(orders).ToList();

        return new PaginatedResult<OrderDto>
        {
            Items = orderDtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<OrderDto?> GetOrderByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var order = await _unitOfWork.Orders
            .GetQueryable()
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        return _mapper.Map<OrderDto>(order);
    }

    public async Task<OrderDto> CreateOrderAsync(string customerId, CreateOrderDto dto, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(customerId))
        {
            throw new ArgumentException("CustomerId is required.", nameof(customerId));
        }

        if (dto.Items.Count == 0)
        {
            throw new InvalidOperationException("Order must contain at least one item.");
        }

        var productIds = dto.Items.Select(i => i.ProductId).Distinct().ToList();
        var products = await _unitOfWork.Products
            .GetQueryable()
            .Where(p => productIds.Contains(p.Id))
            .ToListAsync(cancellationToken);

        var foundProductIds = products.Select(p => p.Id).ToHashSet();
        var missingProductIds = productIds.Where(id => !foundProductIds.Contains(id)).ToList();
        if (missingProductIds.Count > 0)
        {
            var missing = string.Join(", ", missingProductIds);
            throw new InvalidOperationException($"The following products were not found: {missing}");
        }

        var productMap = products.ToDictionary(p => p.Id);

        var aggregatedItems = dto.Items
            .GroupBy(i => i.ProductId)
            .Select(g => new
            {
                ProductId = g.Key,
                Quantity = g.Sum(i => i.Quantity)
            })
            .ToList();

        foreach (var item in aggregatedItems)
        {
            var product = productMap[item.ProductId];
            if (product.StockQuantity < item.Quantity)
            {
                throw new InvalidOperationException(
                    $"Insufficient stock for product '{product.Name}' (Code: {product.Code}). " +
                    $"Requested: {item.Quantity}, Available: {product.StockQuantity}.");
            }
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerId = customerId,
            OrderDate = DateTime.UtcNow,
            Status = OrderStatus.Pending,
            TotalAmount = 0,
            OrderItems = []
        };

        decimal totalAmount = 0;

        foreach (var item in aggregatedItems)
        {
            var product = productMap[item.ProductId];

            product.StockQuantity -= item.Quantity;
            _unitOfWork.Products.Update(product);

            var linePrice = product.Price * item.Quantity;
            totalAmount += linePrice;

            var orderItem = new OrderItem
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                ProductId = product.Id,
                Quantity = item.Quantity,
                Price = product.Price
            };

            order.OrderItems.Add(orderItem);
        }

        order.TotalAmount = totalAmount;

        await _unitOfWork.Orders.AddAsync(order, cancellationToken);

        var orderNotification = new Notification
        {
            Id = Guid.NewGuid(),
            Message = $"Your order has been placed successfully and is currently pending. Order ID: {order.Id}.",
            UserId = customerId,
            Timestamp = DateTime.UtcNow,
            IsProcessed = false
        };
        await _unitOfWork.Notifications.AddAsync(orderNotification, cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var createdOrder = await _unitOfWork.Orders
            .GetQueryable()
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == order.Id, cancellationToken);

        return _mapper.Map<OrderDto>(createdOrder);
    }

    public async Task<OrderDto?> UpdateOrderStatusAsync(Guid id, UpdateOrderStatusDto dto, CancellationToken cancellationToken = default)
    {
        var order = await _unitOfWork.Orders
            .GetQueryable()
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        if (order is null)
        {
            return null;
        }

        if (order.Status == dto.Status)
        {
            return _mapper.Map<OrderDto>(order);
        }

        if (order.Status == OrderStatus.Completed && dto.Status != OrderStatus.Completed)
        {
            throw new InvalidOperationException("Cannot change the status of a completed order.");
        }

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new InvalidOperationException("Cannot change the status of a cancelled order.");
        }

        if (dto.Status == OrderStatus.Cancelled && order.Status == OrderStatus.Pending)
        {
            foreach (var item in order.OrderItems)
            {
                if (item.Product is not null)
                {
                    var product = await _unitOfWork.Products.GetByIdAsync(item.ProductId, cancellationToken);
                    if (product is not null)
                    {
                        product.StockQuantity += item.Quantity;
                        _unitOfWork.Products.Update(product);
                    }
                }
            }
        }

        order.Status = dto.Status;
        _unitOfWork.Orders.Update(order);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var updatedOrder = await _unitOfWork.Orders
            .GetQueryable()
            .Include(o => o.Customer)
            .Include(o => o.OrderItems)
                .ThenInclude(oi => oi.Product)
            .FirstOrDefaultAsync(o => o.Id == id, cancellationToken);

        return _mapper.Map<OrderDto>(updatedOrder);
    }
}
