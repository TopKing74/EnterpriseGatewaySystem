using SupportPlatform.Domain.Enums;

namespace SupportPlatform.Application.DTOs;

public record UserQueryParametersDto
{
    public int PageNumber { get; init; } = 1;

    public int PageSize { get; init; } = 10;

    public string? SearchTerm { get; init; }

    public AccountStatus? AccountStatus { get; init; }

    public string? SortBy { get; init; }

    public bool SortDescending { get; init; } = false;
}
