using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Application.Services;
using DoGholoha.Web.Services;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin.Products;

public class EditModel(IAdminProductService products, ProductImageStorage images) : PageModel
{
    [BindProperty(SupportsGet = true)] public Guid? Id { get; set; }
    [BindProperty] public AdminProductUpsertDto Input { get; set; } = new();
    [BindProperty] public IFormFile? PrimaryUpload { get; set; }
    [BindProperty] public List<IFormFile>? GalleryUploads { get; set; }
    [BindProperty] public string? RemoveGalleryUrl { get; set; }

    public bool IsNew => Id is null || Id == Guid.Empty;
    public IReadOnlyList<string> GalleryList => AdminProductService.ParseGallery(Input.GalleryUrls);

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        SetPageMeta();
        if (!IsNew)
        {
            var p = await products.GetAsync(Id!.Value, ct);
            if (p is null) return NotFound();
            Input = ToInput(p);
        }
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        SetPageMeta();
        try
        {
            await ApplyUploadsAsync(ct);

            if (IsNew)
            {
                var created = await products.CreateAsync(Input, ct);
                TempData["Success"] = "محصول با موفقیت ایجاد شد.";
                return RedirectToPage("./Edit", new { id = created.Id });
            }

            var updated = await products.UpdateAsync(Id!.Value, Input, ct);
            if (updated is null) return NotFound();
            TempData["Success"] = "تغییرات ذخیره شد.";
            return RedirectToPage("./Edit", new { id = Id });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            return Page();
        }
    }

    private void SetPageMeta()
    {
        ViewData["Title"] = IsNew ? "افزودن محصول" : "ویرایش محصول";
        ViewData["ActivePage"] = "Products";
    }

    public async Task<IActionResult> OnPostRemoveImageAsync(CancellationToken ct)
    {
        if (IsNew) return RedirectToPage("./Edit");
        var p = await products.GetAsync(Id!.Value, ct);
        if (p is null) return NotFound();
        Input = ToInput(p);

        if (!string.IsNullOrWhiteSpace(RemoveGalleryUrl))
        {
            var list = AdminProductService.ParseGallery(Input.GalleryUrls).ToList();
            list.RemoveAll(u => string.Equals(u, RemoveGalleryUrl, StringComparison.OrdinalIgnoreCase));
            if (string.Equals(Input.ImageUrl, RemoveGalleryUrl, StringComparison.OrdinalIgnoreCase) && list.Count > 0)
                Input.ImageUrl = list[0];
            else if (string.Equals(Input.ImageUrl, RemoveGalleryUrl, StringComparison.OrdinalIgnoreCase))
                Input.ImageUrl = "/images/products/linen-shirt.svg";
            Input.GalleryUrls = AdminProductService.JoinGallery(list);
            images.TryDelete(RemoveGalleryUrl);
            await products.UpdateAsync(Id!.Value, Input, ct);
            TempData["Success"] = "تصویر حذف شد.";
        }

        return RedirectToPage("./Edit", new { id = Id });
    }

    public async Task<IActionResult> OnPostSetPrimaryAsync(string url, CancellationToken ct)
    {
        if (IsNew || string.IsNullOrWhiteSpace(url)) return RedirectToPage("./Edit");
        var p = await products.GetAsync(Id!.Value, ct);
        if (p is null) return NotFound();
        Input = ToInput(p);
        Input.ImageUrl = url;
        var gallery = AdminProductService.ParseGallery(Input.GalleryUrls).ToList();
        if (!gallery.Contains(url, StringComparer.OrdinalIgnoreCase))
            gallery.Insert(0, url);
        Input.GalleryUrls = AdminProductService.JoinGallery(gallery);
        await products.UpdateAsync(Id!.Value, Input, ct);
        TempData["Success"] = "تصویر اصلی به‌روز شد.";
        return RedirectToPage("./Edit", new { id = Id });
    }

    private async Task ApplyUploadsAsync(CancellationToken ct)
    {
        var gallery = AdminProductService.ParseGallery(Input.GalleryUrls).ToList();

        if (PrimaryUpload is { Length: > 0 })
        {
            var url = await images.SaveAsync(PrimaryUpload, ct)
                ?? throw new InvalidOperationException("آپلود تصویر اصلی ناموفق بود.");
            Input.ImageUrl = url;
            if (!gallery.Contains(url, StringComparer.OrdinalIgnoreCase))
                gallery.Insert(0, url);
        }

        if (GalleryUploads is { Count: > 0 })
        {
            foreach (var file in GalleryUploads.Where(f => f is { Length: > 0 }))
            {
                var url = await images.SaveAsync(file, ct);
                if (!string.IsNullOrEmpty(url) && !gallery.Contains(url, StringComparer.OrdinalIgnoreCase))
                    gallery.Add(url);
            }
        }

        if (string.IsNullOrWhiteSpace(Input.ImageUrl) && gallery.Count > 0)
            Input.ImageUrl = gallery[0];

        Input.GalleryUrls = AdminProductService.JoinGallery(gallery);
    }

    private static AdminProductUpsertDto ToInput(AdminProductDto p) => new()
    {
        Name = p.Name,
        Slug = p.Slug,
        Code = p.Code,
        Description = p.Description,
        Category = p.Category,
        Price = p.Price,
        CompareAtPrice = p.CompareAtPrice,
        ImageUrl = p.ImageUrl,
        GalleryUrls = AdminProductService.JoinGallery(p.GalleryUrls),
        ColorHex = p.ColorHex,
        Brand = p.Brand,
        IsFeatured = p.IsFeatured,
        IsActive = p.IsActive,
        Stock = p.Stock,
        StorePosX = p.StorePosX,
        StorePosY = p.StorePosY,
        StorePosZ = p.StorePosZ,
        StoreZone = p.StoreZone,
        SizesText = p.SizesText
    };
}
