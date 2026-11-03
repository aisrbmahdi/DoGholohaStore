using DoGholoha.Application.Common;
using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;

namespace DoGholoha.Application.Services;

public class ProductService(IUnitOfWork uow) : IProductService
{
    public async Task<IReadOnlyList<ProductListItemDto>> GetAllAsync(
        ProductCategory? category = null,
        string? search = null,
        CancellationToken ct = default)
    {
        var products = await uow.Products.ListAsync(p => p.IsActive, ct);

        IEnumerable<Domain.Entities.Product> query = products;
        if (category.HasValue)
            query = query.Where(p => p.Category == category.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            query = query.Where(p =>
                p.Name.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.Description.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.Brand.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                ProductCodes.Matches(p.Code, s));
        }

        return query
            .OrderByDescending(p => p.IsFeatured)
            .ThenBy(p => p.Name)
            .Select(MapList)
            .ToList();
    }

    public async Task<ProductDetailDto?> GetBySlugAsync(string slug, CancellationToken ct = default)
    {
        var products = await uow.Products.ListAsync(p => p.IsActive && p.Slug == slug, ct);
        var product = products.FirstOrDefault();
        if (product is null) return null;

        var variants = await uow.ProductVariants.ListAsync(v => v.ProductId == product.Id, ct);
        return MapDetail(product, variants);
    }

    public async Task<ProductDetailDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var product = await uow.Products.GetByIdAsync(id, ct);
        if (product is null || !product.IsActive) return null;
        var variants = await uow.ProductVariants.ListAsync(v => v.ProductId == product.Id, ct);
        return MapDetail(product, variants);
    }

    public async Task<IReadOnlyList<StoreProductMarkerDto>> GetStoreMarkersAsync(CancellationToken ct = default)
    {
        var products = await uow.Products.ListAsync(p => p.IsActive && p.StoreZone != "catalog", ct);
        return products.Select(p => new StoreProductMarkerDto(
            p.Id, p.Name, p.Slug, p.Price, p.ColorHex, p.ImageUrl, p.Category,
            p.StorePosX, p.StorePosY, p.StorePosZ, p.StoreZone, p.Code)).ToList();
    }

    public async Task<IReadOnlyList<ProductListItemDto>> GetFeaturedAsync(int take = 8, CancellationToken ct = default)
    {
        var products = await uow.Products.ListAsync(p => p.IsActive && p.IsFeatured, ct);
        return products.Take(take).Select(MapList).ToList();
    }

    private static ProductListItemDto MapList(Domain.Entities.Product p) => new(
        p.Id, p.Name, p.Slug, p.Description, p.Category, CategoryNames.ToPersian(p.Category),
        p.Price, p.CompareAtPrice, AdminProductService.DiscountPercent(p.Price, p.CompareAtPrice),
        p.ImageUrl, p.ColorHex, p.Brand, p.IsFeatured, p.Stock,
        p.StorePosX, p.StorePosY, p.StorePosZ, p.StoreZone, p.Code);

    private static ProductDetailDto MapDetail(
        Domain.Entities.Product p,
        IReadOnlyList<Domain.Entities.ProductVariant> variants) => new(
        p.Id, p.Name, p.Slug, p.Description, p.Category, CategoryNames.ToPersian(p.Category),
        p.Price, p.CompareAtPrice, p.ImageUrl,
        AdminProductService.ParseGallery(p.GalleryUrls),
        p.ColorHex, p.Brand, p.Stock,
        variants.Select(v => new ProductVariantDto(
            v.Id, v.Size, v.Color, v.Sku, v.Stock, v.PriceOverride ?? p.Price)).ToList(),
        p.Code);
}
