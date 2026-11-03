using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;

namespace DoGholoha.Infrastructure.Shipping;

public class ShippingService(IEnumerable<IShippingProviderService> providers) : IShippingService
{
    public IReadOnlyList<ShippingQuoteDto> GetQuotes(string city, decimal orderTotal) =>
        providers.Select(p => p.GetQuote(city, orderTotal)).OrderBy(q => q.Cost).ToList();

    public async Task<ShippingCreateResult> CreateShipmentAsync(
        Guid orderId,
        ShippingProvider provider,
        CancellationToken ct = default)
    {
        var service = providers.FirstOrDefault(p => p.Provider == provider)
            ?? throw new InvalidOperationException("سرویس ارسال یافت نشد.");
        return await service.CreateShipmentAsync(orderId, ct);
    }
}
