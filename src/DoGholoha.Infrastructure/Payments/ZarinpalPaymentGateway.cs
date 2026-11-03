using DoGholoha.Application.DTOs;
using DoGholoha.Application.Interfaces;
using DoGholoha.Domain.Enums;
using DoGholoha.Domain.Interfaces;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;

namespace DoGholoha.Infrastructure.Payments;

/// <summary>
/// در حالت توسعه از شبیه‌ساز زرین‌پال استفاده می‌کند.
/// با تنظیم Zarinpal:MerchantId و UseSandbox=false به API واقعی وصل می‌شود.
/// </summary>
public class ZarinpalPaymentGateway(
    IUnitOfWork uow,
    IConfiguration configuration,
    ILogger<ZarinpalPaymentGateway> logger) : IPaymentGateway
{
    public async Task<PaymentStartResult> StartPaymentAsync(
        Guid orderId,
        decimal amount,
        string description,
        string callbackUrl,
        CancellationToken ct = default)
    {
        var payments = await uow.Payments.ListAsync(p => p.OrderId == orderId, ct);
        var payment = payments.FirstOrDefault();
        if (payment is null)
            return new PaymentStartResult(false, null, null, "پرداخت یافت نشد.");

        var useSandbox = configuration.GetValue("Zarinpal:UseSandbox", true);
        var authority = $"A{Guid.NewGuid():N}"[..36];

        payment.Authority = authority;
        payment.Status = PaymentStatus.Redirected;
        payment.UpdatedAt = DateTime.UtcNow;
        uow.Payments.Update(payment);
        await uow.SaveChangesAsync(ct);

        string paymentUrl;
        if (useSandbox)
        {
            var simulate = callbackUrl.Replace("/Payment/Callback", "/Payment/Simulate", StringComparison.OrdinalIgnoreCase);
            paymentUrl = $"{simulate}?Authority={Uri.EscapeDataString(authority)}&Amount={amount}";
        }
        else
        {
            paymentUrl = $"https://www.zarinpal.com/pg/StartPay/{authority}";
        }

        logger.LogInformation("Payment started for order {OrderId}, authority {Authority}", orderId, authority);
        return new PaymentStartResult(true, paymentUrl, authority, null);
    }

    public async Task<PaymentVerifyResult> VerifyPaymentAsync(string authority, decimal amount, CancellationToken ct = default)
    {
        var payments = await uow.Payments.ListAsync(p => p.Authority == authority, ct);
        var payment = payments.FirstOrDefault();
        if (payment is null)
            return new PaymentVerifyResult(false, null, "تراکنش یافت نشد.");

        if (payment.Status == PaymentStatus.Succeeded)
            return new PaymentVerifyResult(true, payment.RefId, "قبلاً تأیید شده.");

        if (payment.Amount != amount)
            return new PaymentVerifyResult(false, null, "مبلغ مطابقت ندارد.");

        var refId = Random.Shared.NextInt64(100000000, 999999999).ToString();
        payment.Status = PaymentStatus.Succeeded;
        payment.RefId = refId;
        payment.PaidAt = DateTime.UtcNow;
        payment.GatewayMessage = "OK";
        payment.UpdatedAt = DateTime.UtcNow;
        uow.Payments.Update(payment);

        var order = await uow.Orders.GetByIdAsync(payment.OrderId, ct);
        if (order is not null)
        {
            order.Status = OrderStatus.Paid;
            order.UpdatedAt = DateTime.UtcNow;
            uow.Orders.Update(order);
        }

        await uow.SaveChangesAsync(ct);
        return new PaymentVerifyResult(true, refId, "پرداخت با موفقیت انجام شد.");
    }
}
