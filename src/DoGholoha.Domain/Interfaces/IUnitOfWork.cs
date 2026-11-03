using DoGholoha.Domain.Entities;

namespace DoGholoha.Domain.Interfaces;

public interface IUnitOfWork : IAsyncDisposable
{
    IRepository<Product> Products { get; }
    IRepository<ProductVariant> ProductVariants { get; }
    IRepository<Order> Orders { get; }
    IRepository<OrderItem> OrderItems { get; }
    IRepository<Payment> Payments { get; }
    IRepository<Shipment> Shipments { get; }
    IRepository<Customer> Customers { get; }
    IRepository<Address> Addresses { get; }
    Task<int> SaveChangesAsync(CancellationToken ct = default);
}
