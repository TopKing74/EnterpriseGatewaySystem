using SupportPlatform.Application.Common;
using SupportPlatform.Application.DTOs;

namespace SupportPlatform.Application.Interfaces;

public interface IProductService
{
    Task<PaginatedResult<ProductDto>> GetProductsAsync(ProductSearchQuery query, CancellationToken cancellationToken = default);

    Task<ProductDto?> GetProductByIdAsync(Guid id, CancellationToken cancellationToken = default);

    Task<ProductDto> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default);

    Task<ProductDto?> UpdateProductAsync(Guid id, UpdateProductDto dto, CancellationToken cancellationToken = default);

    Task<bool> DeleteProductAsync(Guid id, CancellationToken cancellationToken = default);
}
