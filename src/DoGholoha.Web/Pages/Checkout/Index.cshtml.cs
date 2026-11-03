using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Checkout;

public class IndexModel(
    ICartService cartService,
    IOrderService orderService,
    IShippingService shippingService,
    IPaymentGateway paymentGateway) : PageModel
{
    public CartDto Cart { get; private set; } = new([], 0, 0);
    public IReadOnlyList<ShippingQuoteDto> Quotes { get; private set; } = [];

    [BindProperty] public string FullName { get; set; } = "";
    [BindProperty] public string Phone { get; set; } = "";
    [BindProperty] public string Email { get; set; } = "";
    [BindProperty] public string Province { get; set; } = "تهران";
    [BindProperty] public string City { get; set; } = "تهران";
    [BindProperty] public string Street { get; set; } = "";
    [BindProperty] public string PostalCode { get; set; } = "";
    [BindProperty] public ShippingProvider ShippingProvider { get; set; } = ShippingProvider.Snapp;
    [BindProperty] public string? Notes { get; set; }

    public IActionResult OnGet()
    {
        ViewData["Title"] = "تسویه حساب";
        Cart = cartService.GetCart();
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart/Index");
        Quotes = shippingService.GetQuotes(City, Cart.SubTotal);
        return Page();
    }

    public async Task<IActionResult> OnPostAsync(CancellationToken ct)
    {
        Cart = cartService.GetCart();
        Quotes = shippingService.GetQuotes(City, Cart.SubTotal);
        if (Cart.Items.Count == 0) return RedirectToPage("/Cart/Index");

        if (string.IsNullOrWhiteSpace(FullName) || string.IsNullOrWhiteSpace(Phone) || string.IsNullOrWhiteSpace(Street))
        {
            ModelState.AddModelError(string.Empty, "لطفاً نام، موبایل و آدرس را کامل کنید.");
            return Page();
        }

        var created = await orderService.CreateFromCartAsync(new CheckoutRequest(
            FullName, Phone, Email, Province, City, Street, PostalCode, ShippingProvider, Notes), ct);

        var callback = Url.Page("/Payment/Callback", null, null, Request.Scheme)!;
        var pay = await paymentGateway.StartPaymentAsync(
            created.OrderId, created.Total, $"سفارش {created.OrderNumber}", callback, ct);

        if (!pay.Success || string.IsNullOrEmpty(pay.PaymentUrl))
        {
            ModelState.AddModelError(string.Empty, pay.Error ?? "خطا در اتصال به درگاه");
            return Page();
        }

        return Redirect(pay.PaymentUrl);
    }
}
