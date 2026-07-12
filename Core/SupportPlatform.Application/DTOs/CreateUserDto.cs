namespace SupportPlatform.Application.DTOs;

public record CreateUserDto
{
    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string Password { get; init; } = string.Empty;

    public string ConfirmPassword { get; init; } = string.Empty;

    public IList<string> Roles { get; init; } = [];
}
