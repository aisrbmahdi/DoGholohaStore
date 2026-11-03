using DoGholoha.Application.Interfaces;
using DoGholoha.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace DoGholoha.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddScoped<IProductService, ProductService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddScoped<IAdminProductService, AdminProductService>();
        services.AddScoped<IAdminOrderService, AdminOrderService>();
        return services;
    }
}
