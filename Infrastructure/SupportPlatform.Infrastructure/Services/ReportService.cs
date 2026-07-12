using Microsoft.EntityFrameworkCore;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Infrastructure.Services;

public class ReportService : IReportService
{
    private readonly IUnitOfWork _unitOfWork;

    public ReportService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    public async Task<ReportDto> GetOrderReportAsync(CancellationToken cancellationToken = default)
    {
        var ordersQuery = _unitOfWork.Orders.GetQueryable();

        var statusGroups = await ordersQuery
            .GroupBy(o => o.Status)
            .Select(g => new ReportGroupDto
            {
                Key = g.Key.ToString(),
                Count = g.Count(),
                TotalValue = g.Sum(o => o.TotalAmount),
                AverageValue = g.Any() ? (double)g.Average(o => o.TotalAmount) : 0
            })
            .ToListAsync(cancellationToken);

        var topCustomers = await ordersQuery
            .GroupBy(o => o.CustomerId)
            .Select(g => new ReportGroupDto
            {
                Key = g.Key,
                Count = g.Count(),
                TotalValue = g.Sum(o => o.TotalAmount),
                AverageValue = g.Any() ? (double)g.Average(o => o.TotalAmount) : 0,
                ExtraMetrics = new Dictionary<string, object>
                {
                    { "CompletedOrders", g.Count(o => o.Status == OrderStatus.Completed) },
                    { "CancelledOrders", g.Count(o => o.Status == OrderStatus.Cancelled) }
                }
            })
            .OrderByDescending(g => g.TotalValue)
            .Take(10)
            .ToListAsync(cancellationToken);

        return new ReportDto
        {
            ReportType = "OrderReport",
            GeneratedAt = DateTime.UtcNow,
            Groups = statusGroups.Concat(topCustomers).ToList()
        };
    }

    public async Task<ReportDto> GetProductReportAsync(CancellationToken cancellationToken = default)
    {
        var productsQuery = _unitOfWork.Products.GetQueryable();

        var categoryGroups = await productsQuery
            .GroupBy(p => p.Category != null ? p.Category.Name : "Uncategorized")
            .Select(g => new ReportGroupDto
            {
                Key = g.Key,
                Count = g.Count(),
                TotalValue = g.Sum(p => p.Price * p.StockQuantity),
                AverageValue = g.Any() ? (double)g.Average(p => p.Price) : 0,
                ExtraMetrics = new Dictionary<string, object>
                {
                    { "TotalStockUnits", g.Sum(p => p.StockQuantity) },
                    { "OutOfStockCount", g.Count(p => p.StockQuantity == 0) },
                    { "LowStockCount", g.Count(p => p.StockQuantity > 0 && p.StockQuantity <= 10) }
                }
            })
            .OrderByDescending(g => g.Count)
            .ToListAsync(cancellationToken);

        var stockStatusGroups = await productsQuery
            .GroupBy(p => p.StockQuantity == 0 ? "OutOfStock" :
                          p.StockQuantity <= 10 ? "LowStock" : "InStock")
            .Select(g => new ReportGroupDto
            {
                Key = g.Key,
                Count = g.Count(),
                TotalValue = g.Sum(p => p.Price * p.StockQuantity),
                AverageValue = g.Any() ? g.Average(p => p.StockQuantity) : 0
            })
            .ToListAsync(cancellationToken);

        return new ReportDto
        {
            ReportType = "ProductReport",
            GeneratedAt = DateTime.UtcNow,
            Groups = categoryGroups.Concat(stockStatusGroups).ToList()
        };
    }

    public async Task<ReportDto> GetUserReportAsync(CancellationToken cancellationToken = default)
    {
        var usersQuery = _unitOfWork.Users.GetQueryable();

        var statusGroups = await usersQuery
            .GroupBy(u => u.AccountStatus)
            .Select(g => new ReportGroupDto
            {
                Key = g.Key.ToString(),
                Count = g.Count(),
                TotalValue = 0,
                AverageValue = 0
            })
            .ToListAsync(cancellationToken);

        var orderStatsByUser = await usersQuery
            .Select(u => new
            {
                UserId = u.Id,
                FullName = u.FullName,
                OrderCount = u.Orders.Count,
                TotalSpent = u.Orders.Where(o => o.Status == OrderStatus.Completed).Sum(o => o.TotalAmount)
            })
            .Where(u => u.OrderCount > 0)
            .OrderByDescending(u => u.TotalSpent)
            .Take(10)
            .Select(u => new ReportGroupDto
            {
                Key = u.FullName,
                Count = u.OrderCount,
                TotalValue = u.TotalSpent,
                AverageValue = u.OrderCount > 0 ? (double)(u.TotalSpent / u.OrderCount) : 0
            })
            .ToListAsync(cancellationToken);

        var registrationTrend = await usersQuery
            .GroupBy(u => u.RegistrationDate.Date)
            .Select(g => new ReportGroupDto
            {
                Key = g.Key.ToString("yyyy-MM-dd"),
                Count = g.Count(),
                TotalValue = 0,
                AverageValue = 0
            })
            .OrderByDescending(g => g.Key)
            .Take(30)
            .ToListAsync(cancellationToken);

        return new ReportDto
        {
            ReportType = "UserReport",
            GeneratedAt = DateTime.UtcNow,
            Groups = statusGroups.Concat(orderStatsByUser).Concat(registrationTrend).ToList()
        };
    }
}
