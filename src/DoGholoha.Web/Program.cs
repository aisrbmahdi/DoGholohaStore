using System.Net;
using System.Net.Sockets;
using DoGholoha.Application;
using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Infrastructure;
using DoGholoha.Infrastructure.Persistence;
using DoGholoha.Infrastructure.Persistence.Seed;
using DoGholoha.Web.Services;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Hosting.Server;
using Microsoft.AspNetCore.Hosting.Server.Features;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddHttpContextAccessor();
builder.Services.AddDistributedMemoryCache();
builder.Services.AddSession(options =>
{
    options.IdleTimeout = TimeSpan.FromHours(8);
    options.Cookie.HttpOnly = true;
    options.Cookie.IsEssential = true;
    options.Cookie.Name = ".DoGholoha.Cart";
});
builder.Services.AddScoped<ICartService, SessionCartService>();
builder.Services.AddSingleton<ProductImageStorage>();

builder.Services
    .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
    .AddCookie(options =>
    {
        options.LoginPath = "/Admin/Login";
        options.AccessDeniedPath = "/Admin/Login";
        options.Cookie.Name = ".DoGholoha.Admin";
        options.ExpireTimeSpan = TimeSpan.FromHours(12);
        options.SlidingExpiration = true;
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy("AdminOnly", policy => policy.RequireRole("Admin"));

builder.Services.AddRazorPages(options =>
{
    options.Conventions.AuthorizeFolder("/Admin", "AdminOnly");
    options.Conventions.AllowAnonymousToPage("/Admin/Login");
});

builder.Services.AddResponseCompression(o => o.EnableForHttps = true);
builder.Services.AddResponseCaching();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("StoreSeed");
    try
    {
        await StoreSeed.InitializeAsync(db, logger);
    }
    catch (Exception ex)
    {
        logger.LogError(ex, "Database seed failed. Check ConnectionStrings / Database:Provider.");
        throw;
    }
}

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Error");
    app.UseHsts();
}

app.UseResponseCompression();
if (!app.Environment.IsDevelopment())
    app.UseHttpsRedirection();

app.Lifetime.ApplicationStarted.Register(() =>
{
    var addresses = app.Services.GetRequiredService<IServer>()
        .Features.Get<IServerAddressesFeature>()?.Addresses;
    var port = 5071;
    if (addresses is not null)
    {
        foreach (var address in addresses)
        {
            if (Uri.TryCreate(address, UriKind.Absolute, out var uri) && uri.Port > 0)
            {
                port = uri.Port;
                break;
            }
        }
    }

    var ips = Dns.GetHostAddresses(Dns.GetHostName())
        .Where(ip => ip.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(ip))
        .Select(ip => ip.ToString())
        .Distinct();
    foreach (var ip in ips)
        app.Logger.LogInformation("از گوشی، همین شبکه: http://{Ip}:{Port}", ip, port);
});

if (app.Environment.IsDevelopment())
{
    app.UseStaticFiles();
}
else
{
    app.UseStaticFiles(new StaticFileOptions
    {
        OnPrepareResponse = ctx =>
        {
            ctx.Context.Response.Headers.CacheControl = "public,max-age=604800";
        }
    });
}

app.UseRouting();
app.UseSession();
app.UseAuthentication();
app.UseAuthorization();
app.UseResponseCaching();

app.MapPost("/api/cart/add", async (AddToCartRequest request, ICartService cart, CancellationToken ct) =>
{
    try
    {
        var result = await cart.AddAsync(request, ct);
        return Results.Ok(new { itemCount = result.ItemCount, subTotal = result.SubTotal });
    }
    catch (Exception ex)
    {
        return Results.BadRequest(new { error = ex.Message });
    }
});

app.MapRazorPages();
app.Run();
