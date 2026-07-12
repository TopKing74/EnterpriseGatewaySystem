using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Interfaces;

public interface INotificationService
{
    Task<PaginatedResult<NotificationDto>> GetNotificationsAsync(string userId, int pageNumber, int pageSize, CancellationToken cancellationToken = default);

    Task<NotificationDto?> GetNotificationByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<NotificationDto> CreateNotificationAsync(CreateNotificationDto dto, CancellationToken cancellationToken = default);

    Task<bool> MarkAsProcessedAsync(Guid id, CancellationToken cancellationToken = default);
}
