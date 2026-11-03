using DoGholoha.Domain.Common;
using DoGholoha.Domain.Enums;

namespace DoGholoha.Domain.Entities;

public class Product : BaseEntity
{
    public string Name { get; set; } = string.Empty;
    public string NameEn { get; set; } = string.Empty;
    public string Slug { get; set; } = string.Empty;
    /// <summary>Stable boutique code, digits only, e.g. 1001. Used for search and the photo label.</summary>
    public string Code { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public ProductCategory Category { get; set; }
    public decimal Price { get; set; }
    public decimal? CompareAtPrice { get; set; }
    public string ImageUrl { get; set; } = string.Empty;
    /// <summary>Extra gallery paths separated by |</summary>
    public string GalleryUrls { get; set; } = string.Empty;
    public string ColorHex { get; set; } = "#1a1a1a";
    public string Brand { get; set; } = "دو قلوها";
    public bool IsFeatured { get; set; }
    public bool IsActive { get; set; } = true;
    public int Stock { get; set; }
    public float StorePosX { get; set; }
    public float StorePosY { get; set; }
    public float StorePosZ { get; set; }
    public string StoreZone { get; set; } = "main";

    public ICollection<ProductVariant> Variants { get; set; } = new List<ProductVariant>();
}
