using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Products;

public class IndexModel(IProductService products) : PageModel
{
    public IReadOnlyList<ProductListItemDto> Products { get; private set; } = [];
    [BindProperty(SupportsGet = true)] public ProductCategory? Category { get; set; }
    [BindProperty(SupportsGet = true)] public string? Q { get; set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "کاتالوگ";
        Products = await products.GetAllAsync(Category, Q, ct);
    }
}
