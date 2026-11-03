using DoGholoha.Domain.Common;
using DoGholoha.Domain.Enums;

namespace DoGholoha.Domain.Entities;

public class Shipment : BaseEntity
{
    public Guid OrderId { get; set; }
    public Order Order { get; set; } = null!;
    public ShippingProvider Provider { get; set; }
    public string? TrackingCode { get; set; }
    public string Status { get; set; } = "Created";
    public decimal Cost { get; set; }
    public DateTime? EstimatedDelivery { get; set; }
    public DateTime? ShippedAt { get; set; }
    public string? ProviderResponse { get; set; }
}
