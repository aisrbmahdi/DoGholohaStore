using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin;

public class IndexModel(IAdminOrderService orders) : PageModel
{
    public AdminDashboardDto Dashboard { get; private set; } = null!;

    public async Task OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "داشبورد";
        Dashboard = await orders.GetDashboardAsync(ct);
    }
}
