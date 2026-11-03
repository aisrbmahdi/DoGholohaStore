using DoGholoha.Application.DTOs;
using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.Interfaces;

public interface IProductService
{
    Task<IReadOnlyList<ProductListItemDto>> GetAllAsync(ProductCategory? category = null, string? search = null, CancellationToken ct = default);
    Task<ProductDetailDto?> GetBySlugAsync(string slug, CancellationToken ct = default);
    Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<IReadOnlyList<StoreProductMarkerDto>> GetStoreMarkersAsync(CancellationToken ct = default);
    Task<IReadOnlyList<ProductListItemDto>> GetFeaturedAsync(int take = 8, CancellationToken ct = default);
}
