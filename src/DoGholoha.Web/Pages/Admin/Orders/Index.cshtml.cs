using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin.Orders;

public class IndexModel(IAdminOrderService orders) : PageModel
{
    public IReadOnlyList<AdminOrderRowDto> Items { get; private set; } = [];

    public async Task OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "سفارش‌ها";
        ViewData["ActivePage"] = "Orders";
        Items = await orders.ListRecentAsync(100, ct);
    }
}
