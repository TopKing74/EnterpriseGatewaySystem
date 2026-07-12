using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Application.DTOs;

public record UserDto
{
    public string Id { get; init; } = string.Empty;

    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public string UserName { get; init; } = string.Empty;

    public AccountStatus AccountStatus { get; init; }

    public DateTime RegistrationDate { get; init; }

    public IList<string> Roles { get; init; } = [];
}
