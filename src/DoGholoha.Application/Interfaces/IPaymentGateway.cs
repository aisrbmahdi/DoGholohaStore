using DoGholoha.Application.DTOs;

namespace DoGholoha.Application.Interfaces;

public interface IPaymentGateway
{
    Task<PaymentStartResult> StartPaymentAsync(Guid orderId, decimal amount, string description, string callbackUrl, CancellationToken ct = default);
    Task<PaymentVerifyResult> VerifyPaymentAsync(string authority, decimal amount, CancellationToken ct = default);
}
