using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Entities;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoGholoha.Infrastructure.Shipping;

public class TipaxShippingService(IUnitOfWork uow, ILogger<TipaxShippingService> logger) : IShippingProviderService
{
    public ShippingProvider Provider => ShippingProvider.Tipax;

    public ShippingQuoteDto GetQuote(string city, decimal orderTotal)
    {
        var cost = 55000m;
        if (city.Contains("تهران", StringComparison.OrdinalIgnoreCase)) cost = 40000m;
        if (orderTotal >= 3_000_000) cost = 0;
        return new ShippingQuoteDto(
            ShippingProvider.Tipax,
            "تیپاکس",
            "ارسال مطمئن سراسری با تیپاکس — قابل پیگیری",
            cost,
            3);
    }

    public async Task<ShippingCreateResult> CreateShipmentAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await uow.Orders.GetByIdAsync(orderId, ct);
        if (order is null)
            return new ShippingCreateResult(false, null, "Failed", "سفارش یافت نشد.");

        var tracking = $"TPX{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100000, 999999)}";
        var shipment = new Shipment
        {
            OrderId = orderId,
            Provider = ShippingProvider.Tipax,
            TrackingCode = tracking,
            Status = "InTransit",
            Cost = order.ShippingCost,
            EstimatedDelivery = DateTime.UtcNow.AddDays(3),
            ShippedAt = DateTime.UtcNow,
            ProviderResponse = "Tipax consignment created (sandbox)"
        };

        await uow.Shipments.AddAsync(shipment, ct);
        order.Status = OrderStatus.Shipped;
        order.UpdatedAt = DateTime.UtcNow;
        uow.Orders.Update(order);
        await uow.SaveChangesAsync(ct);

        logger.LogInformation("Tipax shipment {Tracking} for order {OrderId}", tracking, orderId);
        return new ShippingCreateResult(true, tracking, shipment.Status, null);
    }
}
