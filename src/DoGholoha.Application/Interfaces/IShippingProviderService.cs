using DoGholoha.Application.DTOs;
using DoGholoha.Domain.Enums;

namespace DoGholoha.Application.Interfaces;

public interface IShippingProviderService
{
    ShippingProvider Provider { get; }
    ShippingQuoteDto GetQuote(string city, decimal orderTotal);
    Task<ShippingCreateResult> CreateShipmentAsync(Guid orderId, CancellationToken ct = default);
}

public interface IShippingService
{
    IReadOnlyList<ShippingQuoteDto> GetQuotes(string city, decimal orderTotal);
    Task<ShippingCreateResult> CreateShipmentAsync(Guid orderId, ShippingProvider provider, CancellationToken ct = default);
}
