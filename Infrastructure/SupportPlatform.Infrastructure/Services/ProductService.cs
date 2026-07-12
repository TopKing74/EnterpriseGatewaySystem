using System.Linq.Expressions;
using AutoMapper;
using Microsoft.EntityFrameworkCore;
using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;
using SupportPlatform.Application.Interfaces;
using SupportPlatform.Domain.Entities;
using SupportPlatform.Infrastructure.Caching;

namespace SupportPlatform.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IMapper _mapper;
    private readonly ICacheService _cacheService;

    public ProductService(IUnitOfWork unitOfWork, IMapper mapper, ICacheService cacheService)
    {
        _unitOfWork = unitOfWork;
        _mapper = mapper;
        _cacheService = cacheService;
    }

    public async Task<PaginatedResult<ProductDto>> GetProductsAsync(ProductSearchQuery query, CancellationToken cancellationToken = default)
    {
        var pageNumber = query.PageNumber < 1 ? 1 : query.PageNumber;
        var pageSize = query.PageSize < 1 ? 10 : query.PageSize;
        if (pageSize > 100)
            pageSize = 100;

        var cacheKey = BuildProductsListCacheKey(query, pageNumber, pageSize);

        var cached = await _cacheService.GetAsync<PaginatedResult<ProductDto>>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var productsQuery = _unitOfWork.Products
            .GetQueryable()
            .Include(p => p.Category)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(query.SearchTerm))
        {
            var term = query.SearchTerm.Trim().ToLowerInvariant();
            productsQuery = productsQuery.Where(p =>
                p.Name.ToLower().Contains(term) ||
                p.Code.ToLower().Contains(term));
        }

        if (query.CategoryId.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.CategoryId == query.CategoryId.Value);
        }

        if (query.MinPrice.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.Price >= query.MinPrice.Value);
        }

        if (query.MaxPrice.HasValue)
        {
            productsQuery = productsQuery.Where(p => p.Price <= query.MaxPrice.Value);
        }

        productsQuery = ApplySorting(productsQuery, query.SortBy);

        var totalCount = await productsQuery.CountAsync(cancellationToken);

        var products = await productsQuery
            .Skip((pageNumber - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(cancellationToken);

        var productDtos = _mapper.Map<IEnumerable<ProductDto>>(products).ToList();

        var result = new PaginatedResult<ProductDto>
        {
            Items = productDtos,
            TotalCount = totalCount,
            PageNumber = pageNumber,
            PageSize = pageSize
        };

        await _cacheService.SetAsync(cacheKey, result, TimeSpan.FromMinutes(10), cancellationToken);

        return result;
    }

    public async Task<ProductDto?> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var cacheKey = CacheKeys.ProductById(id);

        var cached = await _cacheService.GetAsync<ProductDto>(cacheKey, cancellationToken);
        if (cached is not null)
        {
            return cached;
        }

        var product = await _unitOfWork.Products
            .GetQueryable()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        if (product is null)
        {
            return null;
        }

        var productDto = _mapper.Map<ProductDto>(product);

        await _cacheService.SetAsync(cacheKey, productDto, TimeSpan.FromMinutes(10), cancellationToken);

        return productDto;
    }

    public async Task<ProductDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        var existingCode = await _unitOfWork.Products
            .FindAsync(p => p.Code.ToLower() == dto.Code.ToLower(), cancellationToken);

        if (existingCode.Any())
        {
            throw new InvalidOperationException("A product with this code already exists.");
        }

        var categoryExists = await _unitOfWork.Categories
            .FindAsync(c => c.Id == dto.CategoryId, cancellationToken);

        if (!categoryExists.Any())
        {
            throw new InvalidOperationException("The specified category does not exist.");
        }

        var product = new Product
        {
            Id = Guid.NewGuid(),
            Name = dto.Name,
            Code = dto.Code,
            Price = dto.Price,
            StockQuantity = dto.StockQuantity,
            CategoryId = dto.CategoryId,
            CreatedAt = DateTime.UtcNow
        };

        await _unitOfWork.Products.AddAsync(product, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateProductCacheAsync(product.Id);

        var createdProduct = await _unitOfWork.Products
            .GetQueryable()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == product.Id, cancellationToken);

        return _mapper.Map<ProductDto>(createdProduct);
    }

    public async Task<ProductDto?> UpdateProductAsync(Guid id, UpdateProductDto dto, CancellationToken cancellationToken = default)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return null;
        }

        if (!string.IsNullOrWhiteSpace(dto.Name))
        {
            product.Name = dto.Name;
        }

        if (!string.IsNullOrWhiteSpace(dto.Code))
        {
            var duplicateCode = await _unitOfWork.Products
                .FindAsync(p => p.Code.ToLower() == dto.Code.ToLower() && p.Id != id, cancellationToken);

            if (duplicateCode.Any())
            {
                throw new InvalidOperationException("A product with this code already exists.");
            }

            product.Code = dto.Code;
        }

        if (dto.Price.HasValue)
        {
            product.Price = dto.Price.Value;
        }

        if (dto.StockQuantity.HasValue)
        {
            product.StockQuantity = dto.StockQuantity.Value;
        }

        if (dto.CategoryId.HasValue)
        {
            var categoryExists = await _unitOfWork.Categories
                .FindAsync(c => c.Id == dto.CategoryId.Value, cancellationToken);

            if (!categoryExists.Any())
            {
                throw new InvalidOperationException("The specified category does not exist.");
            }

            product.CategoryId = dto.CategoryId.Value;
        }

        _unitOfWork.Products.Update(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateProductCacheAsync(id);

        var updatedProduct = await _unitOfWork.Products
            .GetQueryable()
            .Include(p => p.Category)
            .FirstOrDefaultAsync(p => p.Id == id, cancellationToken);

        return _mapper.Map<ProductDto>(updatedProduct);
    }

    public async Task<bool> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id, cancellationToken);
        if (product is null)
        {
            return false;
        }

        _unitOfWork.Products.Delete(product);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        await InvalidateProductCacheAsync(id);

        return true;
    }

    private async Task InvalidateProductCacheAsync(Guid productId)
    {
        await _cacheService.RemoveAsync(CacheKeys.ProductById(productId));
        await _cacheService.RemoveAsync(CacheKeys.ProductsListAll());
    }

    private static string BuildProductsListCacheKey(ProductSearchQuery query, int pageNumber, int pageSize)
    {
        var term = query.SearchTerm ?? "null";
        var categoryId = query.CategoryId?.ToString() ?? "null";
        var minPrice = query.MinPrice?.ToString() ?? "null";
        var maxPrice = query.MaxPrice?.ToString() ?? "null";
        var sortBy = query.SortBy ?? "null";

        var hash = $"{term}_{categoryId}_{minPrice}_{maxPrice}_{sortBy}_{pageNumber}_{pageSize}"
            .GetHashCode(StringComparison.Ordinal);

        return CacheKeys.ProductsList(hash.ToString());
    }

    private static IQueryable<Product> ApplySorting(IQueryable<Product> query, string? sortBy)
    {
        if (string.IsNullOrWhiteSpace(sortBy))
        {
            return query.OrderByDescending(p => p.CreatedAt);
        }

        Expression<Func<Product, object>> keySelector = sortBy.ToLowerInvariant() switch
        {
            "name" => p => p.Name,
            "code" => p => p.Code,
            "price" => p => p.Price,
            "stockquantity" => p => p.StockQuantity,
            "createdat" => p => p.CreatedAt,
            "categoryname" => p => p.Category != null ? p.Category.Name : string.Empty,
            _ => p => p.CreatedAt
        };

        var isDescending = sortBy.StartsWith("-", StringComparison.OrdinalIgnoreCase);
        if (isDescending)
        {
            var cleanSortBy = sortBy[1..].ToLowerInvariant();
            keySelector = cleanSortBy switch
            {
                "name" => p => p.Name,
                "code" => p => p.Code,
                "price" => p => p.Price,
                "stockquantity" => p => p.StockQuantity,
                "createdat" => p => p.CreatedAt,
                "categoryname" => p => p.Category != null ? p.Category.Name : string.Empty,
                _ => p => p.CreatedAt
            };
            return query.OrderByDescending(keySelector);
        }

        return query.OrderBy(keySelector);
    }
}
