using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Entities;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;

namespace DoGholoha.Application.Services;

public class OrderService(IUnitOfWork uow, ICartService cartService, IShippingService shippingService) : IOrderService
{
    public async Task<CreateOrderResult> CreateFromCartAsync(CheckoutRequest request, CancellationToken ct = default)
    {
        var cart = cartService.GetCart();
        if (cart.Items.Count == 0)
            throw new InvalidOperationException("سبد خرید خالی است.");

        var quote = shippingService.GetQuotes(request.City, cart.SubTotal)
            .FirstOrDefault(q => q.Provider == request.ShippingProvider)
            ?? throw new InvalidOperationException("روش ارسال نامعتبر است.");

        var orderNumber = $"DG-{DateTime.UtcNow:yyMMdd}-{Random.Shared.Next(1000, 9999)}";
        var order = new Order
        {
            OrderNumber = orderNumber,
            GuestName = request.FullName.Trim(),
            GuestPhone = request.Phone.Trim(),
            GuestEmail = request.Email.Trim(),
            Status = OrderStatus.AwaitingPayment,
            SubTotal = cart.SubTotal,
            ShippingCost = quote.Cost,
            Total = cart.SubTotal + quote.Cost,
            ShippingProvince = request.Province,
            ShippingCity = request.City,
            ShippingStreet = request.Street,
            ShippingPostalCode = request.PostalCode,
            ShippingProvider = request.ShippingProvider,
            Notes = request.Notes
        };

        foreach (var item in cart.Items)
        {
            order.Items.Add(new OrderItem
            {
                ProductId = item.ProductId,
                VariantId = item.VariantId,
                ProductName = item.Name,
                Size = item.Size,
                Color = item.Color,
                Quantity = item.Quantity,
                UnitPrice = item.UnitPrice
            });
        }

        order.Payment = new Payment
        {
            Amount = order.Total,
            Status = PaymentStatus.Pending,
            Gateway = "Zarinpal"
        };

        await uow.Orders.AddAsync(order, ct);
        await uow.SaveChangesAsync(ct);
        cartService.Clear();

        return new CreateOrderResult(order.Id, order.OrderNumber, order.Total);
    }

    public async Task<OrderSummaryDto?> GetByIdAsync(Guid id, CancellationToken ct = default)
    {
        var order = await uow.Orders.GetByIdAsync(id, ct);
        return order is null ? null : await MapAsync(order, ct);
    }

    public async Task<OrderSummaryDto?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default)
    {
        var orders = await uow.Orders.ListAsync(o => o.OrderNumber == orderNumber, ct);
        var order = orders.FirstOrDefault();
        return order is null ? null : await MapAsync(order, ct);
    }

    private async Task<OrderSummaryDto> MapAsync(Order order, CancellationToken ct)
    {
        var items = await uow.OrderItems.ListAsync(i => i.OrderId == order.Id, ct);
        var shipments = await uow.Shipments.ListAsync(s => s.OrderId == order.Id, ct);
        var shipment = shipments.FirstOrDefault();

        return new OrderSummaryDto(
            order.Id,
            order.OrderNumber,
            order.Status,
            order.SubTotal,
            order.ShippingCost,
            order.Total,
            order.ShippingProvider,
            shipment?.TrackingCode,
            order.CreatedAt,
            items.Select(i => new OrderItemDto(
                i.ProductName, i.Size, i.Color, i.Quantity, i.UnitPrice, i.UnitPrice * i.Quantity)).ToList());
    }
}
