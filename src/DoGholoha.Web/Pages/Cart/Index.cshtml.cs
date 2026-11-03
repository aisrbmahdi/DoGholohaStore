using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Cart;

public class IndexModel(ICartService cart) : PageModel
{
    public CartDto Cart { get; private set; } = new([], 0, 0);

    public void OnGet()
    {
        ViewData["Title"] = "سبد خرید";
        Cart = cart.GetCart();
    }

    public IActionResult OnPostUpdate(Guid productId, Guid? variantId, int quantity)
    {
        cart.UpdateQuantity(productId, variantId, quantity);
        return RedirectToPage();
    }

    public IActionResult OnPostRemove(Guid productId, Guid? variantId)
    {
        cart.Remove(productId, variantId);
        return RedirectToPage();
    }
}
