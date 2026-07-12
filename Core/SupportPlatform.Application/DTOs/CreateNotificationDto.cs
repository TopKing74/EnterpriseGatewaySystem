namespace SupportPlatform.Application.DTOs;

public record CreateNotificationDto
{
    public string Message { get; init; } = string.Empty;

    public string UserId { get; init; } = string.Empty;
}
