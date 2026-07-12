namespace SupportPlatform.Application.DTOs;

public record NotificationDto
{
    public Guid Id { get; init; }

    public string Message { get; init; } = string.Empty;

    public DateTime Timestamp { get; init; }

    public bool IsProcessed { get; init; }

    public string UserId { get; init; } = string.Empty;

    public string UserFullName { get; init; } = string.Empty;
}
