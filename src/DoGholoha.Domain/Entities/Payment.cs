using DoGholoha.Domain.Common;
using DoGholoha.Domain.Enums;

namespace DoGholoha.Domain.Entities;

public class Payment : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public decimal Amount { get; set; }
    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;
    public string Gateway { get; set; } = "Zarinpal";
    public string? Authority { get; set; }
    public string? RefId { get; set; }
    public string? GatewayMessage { get; set; }
    public DateTime? PaidAt { get; set; }
}
