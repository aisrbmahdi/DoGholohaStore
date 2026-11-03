using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.DTOs;

public record ProductListItemDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    ProductCategory Category,
    string CategoryName,
    decimal Price,
    decimal? CompareAtPrice,
    int? DiscountPercent,
    string ImageUrl,
    string ColorHex,
    string Brand,
    bool IsFeatured,
    int Stock,
    float StorePosX,
    float StorePosY,
    float StorePosZ,
    string StoreZone,
    string Code);

public record ProductDetailDto(
    Guid Id,
    string Name,
    string Slug,
    string Description,
    ProductCategory Category,
    string CategoryName,
    decimal Price,
    decimal? CompareAtPrice,
    string ImageUrl,
    IReadOnlyList<string> GalleryUrls,
    string ColorHex,
    string Brand,
    int Stock,
    IReadOnlyList<ProductVariantDto> Variants,
    string Code);

public record ProductVariantDto(Guid Id, string Size, string Color, string Sku, int Stock, decimal Price);

public record StoreProductMarkerDto(
    Guid Id,
    string Name,
    string Slug,
    decimal Price,
    string ColorHex,
    string ImageUrl,
    ProductCategory Category,
    float X,
    float Y,
    float Z,
    string Zone,
    string Code);
