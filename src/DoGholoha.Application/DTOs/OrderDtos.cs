using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.DTOs;

public record CheckoutRequest(
    string FullName,
    string Phone,
    string Email,
    string Province,
    string City,
    string Street,
    string PostalCode,
    ShippingProvider ShippingProvider,
    string? Notes);

public record OrderSummaryDto(
    Guid Id,
    string OrderNumber,
    OrderStatus Status,
    decimal SubTotal,
    decimal ShippingCost,
    decimal Total,
    ShippingProvider ShippingProvider,
    string? TrackingCode,
    DateTime CreatedAt,
    IReadOnlyList<OrderItemDto> Items);

public record OrderItemDto(
    string ProductName,
    string? Size,
    string? Color,
    int Quantity,
    decimal UnitPrice,
    decimal LineTotal);

public record CreateOrderResult(Guid OrderId, string OrderNumber, decimal Total);
