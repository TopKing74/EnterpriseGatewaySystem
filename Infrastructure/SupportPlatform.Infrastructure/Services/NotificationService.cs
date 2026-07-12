using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;

namespace SupportPlatform.Infrastructure.Services;

public class NotificationService : INotificationService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;

    public NotificationService(IUnitOfWork unitOfWork, IMapper mapper)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
    }

    public async Task<PaginatedResult<NotificationDto>> GetNotificationsAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken = default)
    {
        if (pageNumber < 1)
            pageNumber = 1;
        if (pageSize < 1)
            pageSize = 10;
        if (pageSize > 100)
            pageSize = 100;

        var query = _unitOfWork.Notifications
            .GetQueryable()
            .Include(n => n.User)
            .Where(n => n.UserId == userId)
            .OrderByDescending(n => n.Timestamp);

        var totalCount = await query.CountAsync(cancellationToken);

        var notifications = await query
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var notificationDtos = _mapper.Map<IEnumerable<NotificationDto>>(notifications).ToList();

        return new PaginatedResult<NotificationDto>
        {
            Items = notificationDtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };
    }

    public async Task<NotificationDto?> GetNotificationByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications
            .GetQueryable()
            .Include(n => n.User)
            .FirstOrDefaultAsync(n => n.Id == id, cancellationToken);

        if (notification is null)
        {
            return null;
        }

        return _mapper.Map<NotificationDto>(notification);
    }

    public async Task<NotificationDto> CreateNotificationAsync(CreateNotificationDto dto, CancellationToken cancellationToken = default)
    {
        var userExists = await _unitOfWork.Users
            .FindAsync(u => u.Id == dto.UserId, cancellationToken);

        if (!userExists.Any())
        {
            throw new InvalidOperationException("The specified user does not exist.");
        }

        var notification = new Notification
        {
            Id = Guid.NewGuid(),
            Message = dto.Message,
            UserId = dto.UserId,
            Timestamp = DateTime.UtcNow,
            IsProcessed = false
        };

        await _unitOfWork.Notifications.AddAsync(notification, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        var createdNotification = await _unitOfWork.Notifications
            .GetQueryable()
            .Include(n => n.User)
            .FirstOrDefaultAsync(n => n.Id == notification.Id, cancellationToken);

        return _mapper.Map<NotificationDto>(createdNotification);
    }

    public async Task<bool> MarkAsProcessedAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var notification = await _unitOfWork.Notifications.GetByIdAsync(id, cancellationToken);
        if (notification is null)
        {
            return false;
        }

        if (notification.IsProcessed)
        {
            return true;
        }

        notification.IsProcessed = true;
        _unitOfWork.Notifications.Update(notification);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return true;
    }
}
