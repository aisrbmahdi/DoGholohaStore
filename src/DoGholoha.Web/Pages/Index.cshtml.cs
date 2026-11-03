using DoGholoha.Application.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages;

public class IndexModel(IProductService products) : PageModel
{
    public int ProductCount { get; private set; }

    public async Task OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "خانه";
        ViewData["BodyClass"] = "home-landing";
        var catalog = await products.GetAllAsync(ct: ct);
        ProductCount = catalog.Count;
    }
}
