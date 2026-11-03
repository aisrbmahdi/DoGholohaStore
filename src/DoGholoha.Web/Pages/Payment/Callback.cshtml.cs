using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Payment;

public class CallbackModel(
    IPaymentGateway paymentGateway,
    IShippingService shippingService,
    IUnitOfWork uow) : PageModel
{
    public bool Success { get; private set; }
    public string Message { get; private set; } = "";
    public string? RefId { get; private set; }
    public string? OrderNumber { get; private set; }
    public string? TrackingCode { get; private set; }
    public string? ShippingName { get; private set; }

    public async Task<IActionResult> OnGetAsync(string? Authority, string? Status, CancellationToken ct)
    {
        ViewData["Title"] = "نتیجه پرداخت";
        if (string.IsNullOrWhiteSpace(Authority) || !string.Equals(Status, "OK", StringComparison.OrdinalIgnoreCase))
        {
            Success = false;
            Message = "پرداخت لغو شد یا ناموفق بود.";
            return Page();
        }

        var payments = await uow.Payments.ListAsync(p => p.Authority == Authority, ct);
        var payment = payments.FirstOrDefault();
        if (payment is null)
        {
            Success = false;
            Message = "تراکنش یافت نشد.";
            return Page();
        }

        var verify = await paymentGateway.VerifyPaymentAsync(Authority, payment.Amount, ct);
        Success = verify.Success;
        Message = verify.Message ?? "";
        RefId = verify.RefId;

        var order = await uow.Orders.GetByIdAsync(payment.OrderId, ct);
        OrderNumber = order?.OrderNumber;

        if (verify.Success && order is not null)
        {
            var ship = await shippingService.CreateShipmentAsync(order.Id, order.ShippingProvider, ct);
            TrackingCode = ship.TrackingCode;
            ShippingName = order.ShippingProvider == ShippingProvider.Snapp ? "اسنپ باکس" : "تیپاکس";
        }

        return Page();
    }
}
