namespace SupportPlatform.Application.DTOs;

public record CategoryDto
{
    public Guid Id { get; init; }

    public string Name { get; init; } = string.Empty;

    public int ProductCount { get; init; }
}
