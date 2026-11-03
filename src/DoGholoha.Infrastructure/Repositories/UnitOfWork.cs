using DoGholoha.Domain.Entities;
using DoGholoha.Domain.Interfaces;
using DoGholoha.Infrastructure.Persistence;

namespace DoGholoha.Infrastructure.Repositories;

public class UnitOfWork(AppDbContext db) : IUnitOfWork
{
    private IRepository<Product>? _products;
    private IRepository<ProductVariant>? _variants;
    private IRepository<Order>? _orders;
    private IRepository<OrderItem>? _orderItems;
    private IRepository<Payment>? _payments;
    private IRepository<Shipment>? _shipments;
    private IRepository<Customer>? _customers;
    private IRepository<Address>? _addresses;

    public IRepository<Product> Products => _products ??= new Repository<Product>(db);
    public IRepository<ProductVariant> ProductVariants => _variants ??= new Repository<ProductVariant>(db);
    public IRepository<Order> Orders => _orders ??= new Repository<Order>(db);
    public IRepository<OrderItem> OrderItems => _orderItems ??= new Repository<OrderItem>(db);
    public IRepository<Payment> Payments => _payments ??= new Repository<Payment>(db);
    public IRepository<Shipment> Shipments => _shipments ??= new Repository<Shipment>(db);
    public IRepository<Customer> Customers => _customers ??= new Repository<Customer>(db);
    public IRepository<Address> Addresses => _addresses ??= new Repository<Address>(db);

    public Task<int> SaveChangesAsync(CancellationToken ct = default) => db.SaveChangesAsync(ct);

    public ValueTask DisposeAsync() => db.DisposeAsync();
}
