using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin.Orders;

public class DetailsModel(IAdminOrderService orders) : PageModel
{
    public AdminOrderDetailDto? Order { get; private set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        Order = await orders.GetOrderAsync(id, ct);
        if (Order is null) return NotFound();
        ViewData["Title"] = $"سفارش {Order.OrderNumber}";
        return Page();
    }
}
