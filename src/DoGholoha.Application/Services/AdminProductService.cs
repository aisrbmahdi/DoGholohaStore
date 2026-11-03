using DoGholoha.Application.Common;
using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Entities;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;

namespace DoGholoha.Application.Services;

public class AdminProductService(IUnitOfWork uow) : IAdminProductService
{
    public async Task<IReadOnlyList<AdminProductDto>> ListAsync(
        string? search = null,
        ProductCategory? category = null,
        bool? activeOnly = null,
        CancellationToken ct = default)
    {
        var products = await uow.Products.ListAsync(ct);
        IEnumerable<Product> q = products;
        if (activeOnly == true) q = q.Where(p => p.IsActive);
        if (category.HasValue) q = q.Where(p => p.Category == category.Value);
        if (!string.IsNullOrWhiteSpace(search))
        {
            var s = search.Trim();
            q = q.Where(p =>
                p.Name.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                p.Slug.Contains(s, StringComparison.OrdinalIgnoreCase) ||
                ProductCodes.Matches(p.Code, s));
        }

        return q.OrderByDescending(p => p.UpdatedAt ?? p.CreatedAt).Select(p => Map(p)).ToList();
    }

    public async Task<AdminProductDto?> GetAsync(Guid id, CancellationToken ct = default)
    {
        var p = await uow.Products.GetByIdAsync(id, ct);
        if (p is null) return null;
        var variants = await uow.ProductVariants.ListAsync(v => v.ProductId == id, ct);
        return Map(p, variants);
    }

    public async Task<AdminProductDto> CreateAsync(AdminProductUpsertDto dto, CancellationToken ct = default)
    {
        Validate(dto);
        var slug = await EnsureUniqueSlugAsync(string.IsNullOrWhiteSpace(dto.Slug) ? dto.Name : dto.Slug!, null, ct);
        var product = new Product();
        Apply(product, dto, slug);
        if (string.IsNullOrWhiteSpace(product.Code))
            product.Code = await NextCodeAsync(ct);
        await uow.Products.AddAsync(product, ct);
        await SyncVariantsAsync(product, dto.SizesText, ct);
        await uow.SaveChangesAsync(ct);
        var variants = await uow.ProductVariants.ListAsync(v => v.ProductId == product.Id, ct);
        return Map(product, variants);
    }

    public async Task<AdminProductDto?> UpdateAsync(Guid id, AdminProductUpsertDto dto, CancellationToken ct = default)
    {
        Validate(dto);
        var product = await uow.Products.GetByIdAsync(id, ct);
        if (product is null) return null;

        var slug = await EnsureUniqueSlugAsync(
            string.IsNullOrWhiteSpace(dto.Slug) ? dto.Name : dto.Slug!, id, ct);
        Apply(product, dto, slug);
        if (string.IsNullOrWhiteSpace(product.Code))
            product.Code = await NextCodeAsync(ct);
        product.UpdatedAt = DateTime.UtcNow;
        uow.Products.Update(product);
        await SyncVariantsAsync(product, dto.SizesText, ct);
        await uow.SaveChangesAsync(ct);
        var variants = await uow.ProductVariants.ListAsync(v => v.ProductId == id, ct);
        return Map(product, variants);
    }

    public async Task<bool> SetActiveAsync(Guid id, bool isActive, CancellationToken ct = default)
    {
        var product = await uow.Products.GetByIdAsync(id, ct);
        if (product is null) return false;
        product.IsActive = isActive;
        product.UpdatedAt = DateTime.UtcNow;
        uow.Products.Update(product);
        await uow.SaveChangesAsync(ct);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id, CancellationToken ct = default) =>
        await SetActiveAsync(id, false, ct);

    private async Task SyncVariantsAsync(Product product, string? sizesText, CancellationToken ct)
    {
        var sizes = ParseSizes(sizesText);
        var existing = await uow.ProductVariants.ListAsync(v => v.ProductId == product.Id, ct);
        // remove tracked via get - ListAsync is no-tracking, so fetch for delete differently
        foreach (var old in existing)
        {
            var tracked = await uow.ProductVariants.GetByIdAsync(old.Id, ct);
            if (tracked is not null) uow.ProductVariants.Remove(tracked);
        }

        var perSize = Math.Max(1, product.Stock / Math.Max(sizes.Count, 1));
        foreach (var size in sizes)
        {
            await uow.ProductVariants.AddAsync(new ProductVariant
            {
                ProductId = product.Id,
                Size = size,
                Color = "اصلی",
                Sku = $"{(string.IsNullOrWhiteSpace(product.Code) ? product.Slug : product.Code)}-{size}".ToUpperInvariant(),
                Stock = perSize
            }, ct);
        }
    }

    private static List<string> ParseSizes(string? sizesText)
    {
        if (string.IsNullOrWhiteSpace(sizesText)) return ["Free"];
        return sizesText.Split([',', '،', '|', ';'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(s => s.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static IReadOnlyList<string> ParseGallery(string? gallery)
    {
        if (string.IsNullOrWhiteSpace(gallery)) return [];
        return gallery.Split('|', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Where(u => u.Length > 0)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();
    }

    public static string JoinGallery(IEnumerable<string> urls) =>
        string.Join("|", urls.Where(u => !string.IsNullOrWhiteSpace(u)).Select(u => u.Trim()).Distinct(StringComparer.OrdinalIgnoreCase));

    private async Task<string> NextCodeAsync(CancellationToken ct)
    {
        var products = await uow.Products.ListAsync(ct);
        return ProductCodes.Next(products.Select(p => p.Code));
    }

    private async Task<string> EnsureUniqueSlugAsync(string raw, Guid? exceptId, CancellationToken ct)
    {
        var baseSlug = slugify(raw);
        var slug = baseSlug;
        var i = 2;
        while (true)
        {
            var existing = await uow.Products.ListAsync(p => p.Slug == slug, ct);
            if (existing.Count == 0 || existing.All(p => exceptId.HasValue && p.Id == exceptId.Value))
                return slug;
            slug = $"{baseSlug}-{i++}";
        }
    }

    private static string slugify(string raw)
    {
        // Prefer SlugHelper if available
        try { return SlugHelper.FromName(raw); }
        catch { return raw.Trim().ToLowerInvariant().Replace(' ', '-'); }
    }

    private static void Validate(AdminProductUpsertDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name))
            throw new InvalidOperationException("نام محصول الزامی است.");
        if (dto.Price < 0)
            throw new InvalidOperationException("قیمت نامعتبر است.");
        if (dto.CompareAtPrice is < 0)
            throw new InvalidOperationException("قیمت قبل از تخفیف نامعتبر است.");
        if (dto.CompareAtPrice is decimal c && c > 0 && c <= dto.Price)
            throw new InvalidOperationException("برای تخفیف، قیمت قبلی باید از قیمت فروش بیشتر باشد.");
        if (dto.Stock < 0)
            throw new InvalidOperationException("موجودی نامعتبر است.");
    }

    private static void Apply(Product product, AdminProductUpsertDto dto, string slug)
    {
        product.Name = dto.Name.Trim();
        product.NameEn = slug;
        product.Slug = slug;
        if (!string.IsNullOrWhiteSpace(dto.Code))
            product.Code = ProductCodes.Normalize(dto.Code);
        product.Description = dto.Description?.Trim() ?? "";
        product.Category = dto.Category;
        product.Price = dto.Price;
        product.CompareAtPrice = dto.CompareAtPrice is > 0 ? dto.CompareAtPrice : null;
        product.ImageUrl = string.IsNullOrWhiteSpace(dto.ImageUrl) ? "/images/products/linen-shirt.svg" : dto.ImageUrl.Trim();
        product.GalleryUrls = JoinGallery(ParseGallery(dto.GalleryUrls));
        product.ColorHex = string.IsNullOrWhiteSpace(dto.ColorHex) ? "#1a1a1a" : dto.ColorHex.Trim();
        product.Brand = string.IsNullOrWhiteSpace(dto.Brand) ? "دو قلوها" : dto.Brand.Trim();
        product.IsFeatured = dto.IsFeatured;
        product.IsActive = dto.IsActive;
        product.Stock = dto.Stock;
        product.StorePosX = dto.StorePosX;
        product.StorePosY = dto.StorePosY;
        product.StorePosZ = dto.StorePosZ;
        product.StoreZone = string.IsNullOrWhiteSpace(dto.StoreZone) ? "main" : dto.StoreZone.Trim();
    }

    private static AdminProductDto Map(Product p, IReadOnlyList<ProductVariant>? variants = null)
    {
        var sizes = variants is { Count: > 0 }
            ? string.Join(",", variants.Select(v => v.Size))
            : "S,M,L,XL";
        return new(
            p.Id, p.Name, p.Slug, p.Description, p.Category, CategoryNames.ToPersian(p.Category),
            p.Price, p.CompareAtPrice, DiscountPercent(p.Price, p.CompareAtPrice),
            p.ImageUrl, ParseGallery(p.GalleryUrls), p.ColorHex, p.Brand, p.IsFeatured, p.IsActive, p.Stock,
            p.StorePosX, p.StorePosY, p.StorePosZ, p.StoreZone, sizes, p.CreatedAt, p.Code);
    }

    public static int? DiscountPercent(decimal price, decimal? compareAt)
    {
        if (compareAt is not decimal c || c <= price || c <= 0) return null;
        return (int)Math.Round((1 - (price / c)) * 100m);
    }
}
