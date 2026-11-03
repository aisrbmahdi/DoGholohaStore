using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Products;

public class DetailsModel(IProductService products, ICartService cart) : PageModel
{
    public ProductDetailDto? Product { get; private set; }

    [BindProperty] public Guid? VariantId { get; set; }
    [BindProperty] public int Quantity { get; set; } = 1;

    public async Task<IActionResult> OnGetAsync(string slug, CancellationToken ct)
    {
        Product = await products.GetBySlugAsync(slug, ct);
        if (Product is null) return NotFound();
        ViewData["Title"] = Product.Name;
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(string slug, CancellationToken ct)
    {
        Product = await products.GetBySlugAsync(slug, ct);
        if (Product is null) return NotFound();

        await cart.AddAsync(new AddToCartRequest(Product.Id, VariantId, Quantity), ct);
        TempData["Toast"] = "به سبد خرید اضافه شد";
        return RedirectToPage("/Cart/Index");
    }
}
