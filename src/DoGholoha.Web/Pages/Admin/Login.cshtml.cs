using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DoGholoha.Web.Pages.Admin;

[AllowAnonymous]
public class LoginModel(IConfiguration configuration) : PageModel
{
    [BindProperty] public string Username { get; set; } = "";
    [BindProperty] public string Password { get; set; } = "";
    public string? Error { get; private set; }

    public IActionResult OnGet()
    {
        ViewData["Title"] = "ورود ادمین";
        if (User.Identity?.IsAuthenticated == true && User.IsInRole("Admin"))
            return RedirectToPage("/Admin/Index");
        return Page();
    }

    public async Task<IActionResult> OnPostAsync()
    {
        ViewData["Title"] = "ورود ادمین";
        var expectedUser = configuration["Admin:Username"] ?? "admin";
        var expectedPass = configuration["Admin:Password"] ?? "";

        if (!string.Equals(Username?.Trim(), expectedUser, StringComparison.Ordinal) ||
            !string.Equals(Password, expectedPass, StringComparison.Ordinal))
        {
            Error = "نام کاربری یا رمز عبور اشتباه است.";
            return Page();
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.Name, expectedUser),
            new(ClaimTypes.Role, "Admin")
        };
        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await HttpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                IsPersistent = true,
                ExpiresUtc = DateTimeOffset.UtcNow.AddHours(12)
            });

        return RedirectToPage("/Admin/Index");
    }
}
