using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Store;

public class IndexModel(IProductService products) : PageModel
{
    public IReadOnlyList<StoreProductMarkerDto> Markers { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "بوتیک سه‌بعدی";
        ViewData["BodyClass"] = "store-home is-store-playing";
        Markers = await products.GetStoreMarkersAsync(ct);
    }
}
