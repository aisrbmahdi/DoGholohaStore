using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;

namespace DoGholoha.Application.Services;

public class AdminOrderService(IUnitOfWork uow) : IAdminOrderService
{
    public async Task<AdminDashboardDto> GetDashboardAsync(CancellationToken ct = default)
    {
        var products = await uow.Products.ListAsync(ct);
        var orders = await uow.Orders.ListAsync(ct);
        var paid = orders.Where(o =>
            o.Status is OrderStatus.Paid or OrderStatus.Processing or OrderStatus.Shipped or OrderStatus.Delivered).ToList();

        var recent = orders
            .OrderByDescending(o => o.CreatedAt)
            .Take(8)
            .Select(Map)
            .ToList();

        var customers = await uow.Customers.ListAsync(ct);
        return new AdminDashboardDto(
            products.Count,
            products.Count(p => p.IsActive),
            orders.Count,
            paid.Count,
            paid.Sum(o => o.Total),
            recent,
            customers.Count);
    }

    public async Task<IReadOnlyList<AdminOrderRowDto>> ListRecentAsync(int take = 50, CancellationToken ct = default)
    {
        var orders = await uow.Orders.ListAsync(ct);
        return orders.OrderByDescending(o => o.CreatedAt).Take(take).Select(Map).ToList();
    }

    public async Task<AdminOrderDetailDto?> GetOrderAsync(Guid id, CancellationToken ct = default)
    {
        var order = await uow.Orders.GetByIdAsync(id, ct);
        if (order is null) return null;
        var items = await uow.OrderItems.ListAsync(i => i.OrderId == id, ct);
        var shipments = await uow.Shipments.ListAsync(s => s.OrderId == id, ct);
        var ship = shipments.FirstOrDefault();
        return new AdminOrderDetailDto(
            order.Id,
            order.OrderNumber,
            order.GuestName,
            order.GuestPhone,
            order.GuestEmail,
            order.Status,
            order.SubTotal,
            order.ShippingCost,
            order.Total,
            order.ShippingProvider,
            $"{order.ShippingProvince}، {order.ShippingCity}، {order.ShippingStreet} — {order.ShippingPostalCode}",
            ship?.TrackingCode,
            order.Notes,
            order.CreatedAt,
            items.Select(i => new AdminOrderItemDto(i.ProductName, i.Size, i.Color, i.Quantity, i.UnitPrice)).ToList());
    }

    public async Task<bool> UpdateStatusAsync(Guid id, OrderStatus status, string? trackingCode = null, CancellationToken ct = default)
    {
        var order = await uow.Orders.GetByIdAsync(id, ct);
        if (order is null) return false;

        order.Status = status;
        order.UpdatedAt = DateTime.UtcNow;
        uow.Orders.Update(order);

        if (!string.IsNullOrWhiteSpace(trackingCode) || status is OrderStatus.Shipped or OrderStatus.Delivered)
        {
            var shipments = await uow.Shipments.ListAsync(s => s.OrderId == id, ct);
            var ship = shipments.FirstOrDefault();
            if (ship is not null)
            {
                var tracked = await uow.Shipments.GetByIdAsync(ship.Id, ct);
                if (tracked is not null)
                {
                    if (!string.IsNullOrWhiteSpace(trackingCode))
                        tracked.TrackingCode = trackingCode.Trim();
                    tracked.Status = status switch
                    {
                        OrderStatus.Delivered => "Delivered",
                        OrderStatus.Shipped => "Shipped",
                        _ => tracked.Status
                    };
                    uow.Shipments.Update(tracked);
                }
            }
            else if (!string.IsNullOrWhiteSpace(trackingCode))
            {
                await uow.Shipments.AddAsync(new Domain.Entities.Shipment
                {
                    OrderId = id,
                    Provider = order.ShippingProvider,
                    TrackingCode = trackingCode.Trim(),
                    Status = status == OrderStatus.Delivered ? "Delivered" : "Shipped",
                    ShippedAt = DateTime.UtcNow
                }, ct);
            }
        }

        await uow.SaveChangesAsync(ct);
        return true;
    }

    private static AdminOrderRowDto Map(Domain.Entities.Order o) => new(
        o.Id,
        o.OrderNumber,
        o.GuestName,
        o.GuestPhone,
        o.Status,
        o.Total,
        o.ShippingProvider,
        o.CreatedAt);
}
