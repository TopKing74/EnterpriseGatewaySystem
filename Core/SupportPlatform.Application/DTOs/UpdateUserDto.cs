using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Application.DTOs;

public record UpdateUserDto
{
    public string FullName { get; init; } = string.Empty;

    public string Email { get; init; } = string.Empty;

    public AccountStatus? AccountStatus { get; init; }

    public IList<string> Roles { get; init; } = [];
}
