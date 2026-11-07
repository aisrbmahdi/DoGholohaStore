using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin.Products;

public class IndexModel(IAdminProductService products) : PageModel
{
    public IReadOnlyList<AdminProductDto> Items { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }
    [BindProperty(SupportsGet = true)] public ProductCategory? Category { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "محصولات";
        ViewData["ActivePage"] = "Products";
        Items = await products.ListAsync(Q, Category, null, ct);
    }

    public async Task<IActionResult> OnPostToggleAsync(Guid id, bool active, CancellationToken ct)
    {
        await products.SetActiveAsync(id, active, ct);
        TempData["Success"] = active ? "محصول فعال شد." : "محصول غیرفعال شد.";
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteAsync(Guid id, CancellationToken ct)
    {
        await products.DeleteAsync(id, ct);
        TempData["Success"] = "محصول غیرفعال (حذف نرم) شد.";
        return RedirectToPage();
    }
}
