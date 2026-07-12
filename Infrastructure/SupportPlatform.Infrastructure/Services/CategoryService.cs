using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;
using SupportPlatform.Infrastructure.Caching;

namespace SupportPlatform.Infrastructure.Services;

public class CategoryService : ICategoryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICacheService _cacheService;

    public CategoryService(IUnitOfWork unitOfWork, IMapper mapper, ICacheService cacheService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cacheService = cacheService;
    }

    public async Task<IEnumerable<CategoryDto>> GetAllCategoriesAsync(CancellationToken cancellationToken = default)
    {
        var cached = await _cacheService.GetAsync<IEnumerable<CategoryDto>>(CacheKeys.CategoriesListKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var categories = await _unitOfWork.Categories
            .GetQueryable()
            .Include(c => c.Products)
            .ToListAsync(cancellationToken);

        var categoryDtos = _mapper.Map<IEnumerable<CategoryDto>>(categories);

        await _cacheService.SetAsync(CacheKeys.CategoriesListKey, categoryDtos, TimeSpan.FromMinutes(10), cancellationToken);

        return categoryDtos;
    }

    public async Task<CategoryDto?> GetCategoryByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.CategoryById(id);

        var cached = await _cacheService.GetAsync<CategoryDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var category = await _unitOfWork.Categories
            .GetQueryable()
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            return null;
        }

        var categoryDto = _mapper.Map<CategoryDto>(category);

        await _cacheService.SetAsync(cacheKey, categoryDto, TimeSpan.FromMinutes(10), cancellationToken);

        return categoryDto;
    }

    public async Task<CategoryDto> CreateCategoryAsync(CreateCategoryDto dto, CancellationToken cancellationToken = default)
    {
        var existing = await _unitOfWork.Categories
            .FindAsync(c => c.Name.ToLower() == dto.Name.ToLower(), cancellationToken);

        if (existing.Any())
        {
            throw new InvalidOperationException("A category with this name already exists.");
        }

        var category = new Category
        {
            Id = Guid.NewGuid(),
            Name = dto.Name
        };

        await _unitOfWork.Categories.AddAsync(category, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateCategoryCacheAsync(category.Id);

        return _mapper.Map<CategoryDto>(category);
    }

    public async Task<CategoryDto?> UpdateCategoryAsync(Guid id, CreateCategoryDto dto, CancellationToken cancellationToken = default)
    {
        var category = await _unitOfWork.Categories.GetByIdAsync(id, cancellationToken);
        if (category is null)
        {
            return null;
        }

        var duplicate = await _unitOfWork.Categories
            .FindAsync(c => c.Name.ToLower() == dto.Name.ToLower() && c.Id != id, cancellationToken);

        if (duplicate.Any())
        {
            throw new InvalidOperationException("A category with this name already exists.");
        }

        category.Name = dto.Name;
        _unitOfWork.Categories.Update(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateCategoryCacheAsync(id);

        return _mapper.Map<CategoryDto>(category);
    }

    public async Task<bool> DeleteCategoryAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var category = await _unitOfWork.Categories
            .GetQueryable()
            .Include(c => c.Products)
            .FirstOrDefaultAsync(c => c.Id == id, cancellationToken);

        if (category is null)
        {
            return false;
        }

        if (category.Products.Count > 0)
        {
            throw new InvalidOperationException("Cannot delete a category that has associated products.");
        }

        _unitOfWork.Categories.Delete(category);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateCategoryCacheAsync(id);

        return true;
    }

    private async Task InvalidateCategoryCacheAsync(Guid categoryId)
    {
        await _cacheService.RemoveAsync(CacheKeys.CategoryById(categoryId));
        await _cacheService.RemoveAsync(CacheKeys.CategoriesListKey);
    }
}
