using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Interfaces;

public interface ICategoryService
{
    Task<IEnumerable<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default);

    Task<CategoryDto?> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto, CancellationToken cancellationToken = default);

    Task<CategoryDto?> UpdateCategoryAsync(Guid id, CreateCategoryDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default);
}
