using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.DTOs;

public record AdminProductDto(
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
    IReadOnlyList<string> GalleryUrls,
    string ColorHex,
    string Brand,
    bool IsFeatured,
    bool IsActive,
    int Stock,
    float StorePosX,
    float StorePosY,
    float StorePosZ,
    string StoreZone,
    string SizesText,
    DateTime CreatedAt,
    string Code);

public record AdminProductUpsertDto
{
    public string Name { get; set; } = "";
    public string? Slug { get; set; }
    public string? Code { get; set; }
    public string Description { get; set; } = "";
    public ProductCategory Category { get; set; } = ProductCategory.Clothing;
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public string ImageUrl { get; set; } = "/images/products/linen-shirt.svg";
    public string GalleryUrls { get; set; } = "";
    public string ColorHex { get; set; } = "#1a1a1a";
    public string Brand { get; set; } = "دو قلوها";
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public int Stock { get; set; }
    public float StorePosX { get; set; }
    public float StorePosY { get; set; } = 1.2f;
    public float StorePosZ { get; set; }
    public string StoreZone { get; set; } = "main";
    /// <summary>Comma-separated sizes e.g. S,M,L,XL</summary>
    public string SizesText { get; set; } = "S,M,L,XL";
}

public record AdminDashboardDto(
    int ProductCount,
    int ActiveProductCount,
    int OrderCount,
    int PaidOrderCount,
    decimal Revenue,
    IReadOnlyList<AdminOrderRowDto> RecentOrders,
    int CustomerCount);

public record AdminOrderRowDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    string Phone,
    OrderStatus Status,
    decimal Total,
    ShippingProvider ShippingProvider,
    DateTime CreatedAt);

public record AdminOrderDetailDto(
    Guid Id,
    string OrderNumber,
    string CustomerName,
    string Phone,
    string Email,
    OrderStatus Status,
    decimal SubTotal,
    decimal ShippingCost,
    decimal Total,
    ShippingProvider ShippingProvider,
    string Address,
    string? TrackingCode,
    string? Notes,
    DateTime CreatedAt,
    IReadOnlyList<AdminOrderItemDto> Items);

public record AdminOrderItemDto(string ProductName, string? Size, string? Color, int Quantity, decimal UnitPrice);
