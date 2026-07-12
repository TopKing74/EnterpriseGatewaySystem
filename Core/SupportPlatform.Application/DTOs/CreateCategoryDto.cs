namespace SupportPlatform.Application.DTOs;

public record CreateCategoryDto
{
    public string Name { get; init; } = string.Empty;
}
