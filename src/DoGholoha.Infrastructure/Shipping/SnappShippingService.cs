using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Entities;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;
using Microsoft.Extensions.Logging;

namespace DoGholoha.Infrastructure.Shipping;

public class SnappShippingService(IUnitOfWork uow, ILogger<SnappShippingService> logger) : IShippingProviderService
{
    public ShippingProvider Provider => ShippingProvider.Snapp;

    public ShippingQuoteDto GetQuote(string city, decimal orderTotal)
    {
        var isTehran = city.Contains("تهران", StringComparison.OrdinalIgnoreCase);
        var cost = isTehran ? 45000m : 75000m;
        if (orderTotal >= 2_000_000) cost = 0;
        return new ShippingQuoteDto(
            ShippingProvider.Snapp,
            "اسنپ باکس",
            isTehran ? "ارسال سریع درون‌شهری با اسنپ" : "ارسال بین‌شهری با اسنپ",
            cost,
            isTehran ? 1 : 2);
    }

    public async Task<ShippingCreateResult> CreateShipmentAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await uow.Orders.GetByIdAsync(orderId, ct);
        if (order is null)
            return new ShippingCreateResult(false, null, "Failed", "سفارش یافت نشد.");

        var tracking = $"SNP{DateTime.UtcNow:yyMMdd}{Random.Shared.Next(100000, 999999)}";
        var shipment = new Shipment
        {
            OrderId = orderId,
            Provider = ShippingProvider.Snapp,
            TrackingCode = tracking,
            Status = "PickedUp",
            Cost = order.ShippingCost,
            EstimatedDelivery = DateTime.UtcNow.AddDays(order.ShippingCity.Contains("تهران") ? 1 : 2),
            ShippedAt = DateTime.UtcNow,
            ProviderResponse = "Snapp Box order created (sandbox)"
        };

        await uow.Shipments.AddAsync(shipment, ct);
        order.Status = OrderStatus.Shipped;
        order.UpdatedAt = DateTime.UtcNow;
        uow.Orders.Update(order);
        await uow.SaveChangesAsync(ct);

        logger.LogInformation("Snapp shipment {Tracking} for order {OrderId}", tracking, orderId);
        return new ShippingCreateResult(true, tracking, shipment.Status, null);
    }
}
