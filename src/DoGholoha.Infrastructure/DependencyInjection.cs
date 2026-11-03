using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Interfaces;
using DoGholoha.Infrastructure.Payments;
using DoGholoha.Infrastructure.Persistence;
using DoGholoha.Infrastructure.Repositories;
using DoGholoha.Infrastructure.Shipping;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DoGholoha.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services, IConfiguration configuration)
    {
        var provider = configuration["Database:Provider"] ?? "SqlServer";
        var connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? "Data Source=dogholoha.dev.db";

        services.AddDbContext<AppDbContext>(options =>
        {
            if (provider.Equals("Sqlite", StringComparison.OrdinalIgnoreCase))
            {
                options.UseSqlite(connectionString, sql => sql.CommandTimeout(60));
            }
            else
            {
                options.UseSqlServer(connectionString, sql =>
                {
                    sql.MigrationsAssembly(typeof(AppDbContext).Assembly.FullName);
                    sql.CommandTimeout(60);
                });
            }
        });

        services.AddScoped<IUnitOfWork, UnitOfWork>();
        services.AddScoped(typeof(IRepository<>), typeof(Repository<>));

        services.AddScoped<IPaymentGateway, ZarinpalPaymentGateway>();
        services.AddScoped<IShippingProviderService, SnappShippingService>();
        services.AddScoped<IShippingProviderService, TipaxShippingService>();
        services.AddScoped<IShippingService, ShippingService>();

        services.AddMemoryCache();

        return services;
    }
}
