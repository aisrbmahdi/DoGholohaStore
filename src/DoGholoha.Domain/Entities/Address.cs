using DoGholoha.Domain.Common;

namespace DoGholoha.Domain.Entities;

public class Address : BaseEntity
{
    public Guid CustomerId { get; set; }
    public Customer Customer { get; set; } = null!;
    public string Title { get; set; } = "منزل";
    public string Province { get; set; } = string.Empty;
    public string City { get; set; } = string.Empty;
    public string Street { get; set; } = string.Empty;
    public string PostalCode { get; set; } = string.Empty;
    public string? Plaque { get; set; }
    public string? Unit { get; set; }
    public bool IsDefault { get; set; }
}
