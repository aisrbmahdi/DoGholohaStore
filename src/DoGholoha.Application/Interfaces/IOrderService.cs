using DoGholoha.Application.DTOs;

namespace DoGholoha.Application.Interfaces;

public interface IOrderService
{
    Task<CreateOrderResult> CreateFromCartAsync(CheckoutRequest request, CancellationToken ct = default);
    Task<OrderSummaryDto?> GetByIdAsync(Guid id, CancellationToken ct = default);
    Task<OrderSummaryDto?> GetByOrderNumberAsync(string orderNumber, CancellationToken ct = default);
}
