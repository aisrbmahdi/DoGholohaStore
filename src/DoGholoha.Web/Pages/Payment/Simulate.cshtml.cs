using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Payment;

public class SimulateModel(IUnitOfWork uow) : PageModel
{
    [BindProperty(SupportsGet = true)] public string Authority { get; set; } = "";
    [BindProperty(SupportsGet = true)] public decimal Amount { get; set; }
    public string OrderNumber { get; private set; } = "";

    public async Task<IActionResult> OnGetAsync(CancellationToken ct)
    {
        ViewData["Title"] = "درگاه آزمایشی";
        var payments = await uow.Payments.ListAsync(p => p.Authority == Authority, ct);
        var payment = payments.FirstOrDefault();
        if (payment is null) return NotFound();
        var order = await uow.Orders.GetByIdAsync(payment.OrderId, ct);
        OrderNumber = order?.OrderNumber ?? "";
        Amount = payment.Amount;
        return Page();
    }
}
