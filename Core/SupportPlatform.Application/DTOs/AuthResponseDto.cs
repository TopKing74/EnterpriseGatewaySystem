namespace SupportPlatform.Application.DTOs;

public record AuthResponseDto
{
    public string Token { get; init; } = string.Empty;

    public string RefreshToken { get; init; } = string.Empty;

    public DateTime Expiration { get; init; }
}
