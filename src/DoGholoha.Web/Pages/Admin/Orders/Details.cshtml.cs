using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin.Orders;

public class DetailsModel(IAdminOrderService orders) : PageModel
{
    public AdminOrderDetailDto? Order { get; private set; }

    [BindProperty] public OrderStatus Status { get; set; }
    [BindProperty] public string? TrackingCode { get; set; }

    public async Task<IActionResult> OnGetAsync(Guid id, CancellationToken ct)
    {
        Order = await orders.GetOrderAsync(id, ct);
        if (Order is null) return NotFound();
        ViewData["Title"] = $"سفارش {Order.OrderNumber}";
        ViewData["ActivePage"] = "Orders";
        Status = Order.Status;
        TrackingCode = Order.TrackingCode;
        return Page();
    }

    public async Task<IActionResult> OnPostUpdateStatusAsync(Guid id, CancellationToken ct)
    {
        var ok = await orders.UpdateStatusAsync(id, Status, TrackingCode, ct);
        if (!ok) return NotFound();
        TempData["Success"] = "وضعیت سفارش به‌روز شد.";
        return RedirectToPage(new { id });
    }
}
