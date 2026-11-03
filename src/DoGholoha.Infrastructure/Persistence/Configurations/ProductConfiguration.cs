using DoGholoha.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DoGholoha.Infrastructure.Persistence.Configurations;

public class ProductConfiguration : IEntityTypeConfiguration<Product>
{
    public void Configure(EntityTypeBuilder<Product> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.Slug).HasMaxLength(220).IsRequired();
        builder.HasIndex(x => x.Slug).IsUnique();
        builder.Property(x => x.Code).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.Property(x => x.Description).HasMaxLength(2000);
        builder.Property(x => x.Price).HasPrecision(18, 0);
        builder.Property(x => x.CompareAtPrice).HasPrecision(18, 0);
        builder.Property(x => x.ImageUrl).HasMaxLength(500);
        builder.Property(x => x.GalleryUrls).HasMaxLength(2000);
        builder.Property(x => x.ColorHex).HasMaxLength(16);
        builder.Property(x => x.Brand).HasMaxLength(100);
        builder.Property(x => x.StoreZone).HasMaxLength(50);
        builder.HasMany(x => x.Variants).WithOne(x => x.Product).HasForeignKey(x => x.ProductId);
    }
}

public class ProductVariantConfiguration : IEntityTypeConfiguration<ProductVariant>
{
    public void Configure(EntityTypeBuilder<ProductVariant> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Size).HasMaxLength(20);
        builder.Property(x => x.Color).HasMaxLength(50);
        builder.Property(x => x.Sku).HasMaxLength(64);
        builder.Property(x => x.PriceOverride).HasPrecision(18, 0);
        builder.HasIndex(x => x.Sku);
    }
}

public class OrderConfiguration : IEntityTypeConfiguration<Order>
{
    public void Configure(EntityTypeBuilder<Order> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.OrderNumber).HasMaxLength(32).IsRequired();
        builder.HasIndex(x => x.OrderNumber).IsUnique();
        builder.Property(x => x.GuestName).HasMaxLength(120);
        builder.Property(x => x.GuestPhone).HasMaxLength(20);
        builder.Property(x => x.GuestEmail).HasMaxLength(200);
        builder.Property(x => x.SubTotal).HasPrecision(18, 0);
        builder.Property(x => x.ShippingCost).HasPrecision(18, 0);
        builder.Property(x => x.Total).HasPrecision(18, 0);
        builder.Property(x => x.ShippingProvince).HasMaxLength(80);
        builder.Property(x => x.ShippingCity).HasMaxLength(80);
        builder.Property(x => x.ShippingStreet).HasMaxLength(400);
        builder.Property(x => x.ShippingPostalCode).HasMaxLength(20);
        builder.HasMany(x => x.Items).WithOne(x => x.Order).HasForeignKey(x => x.OrderId);
        builder.HasOne(x => x.Payment).WithOne(x => x.Order).HasForeignKey<Payment>(x => x.OrderId);
        builder.HasOne(x => x.Shipment).WithOne(x => x.Order).HasForeignKey<Shipment>(x => x.OrderId);
    }
}

public class OrderItemConfiguration : IEntityTypeConfiguration<OrderItem>
{
    public void Configure(EntityTypeBuilder<OrderItem> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.ProductName).HasMaxLength(200);
        builder.Property(x => x.Size).HasMaxLength(20);
        builder.Property(x => x.Color).HasMaxLength(50);
        builder.Property(x => x.UnitPrice).HasPrecision(18, 0);
        builder.Ignore(x => x.LineTotal);
        builder.HasOne(x => x.Product).WithMany().HasForeignKey(x => x.ProductId).OnDelete(DeleteBehavior.Restrict);
    }
}

public class PaymentConfiguration : IEntityTypeConfiguration<Payment>
{
    public void Configure(EntityTypeBuilder<Payment> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Amount).HasPrecision(18, 0);
        builder.Property(x => x.Gateway).HasMaxLength(50);
        builder.Property(x => x.Authority).HasMaxLength(100);
        builder.Property(x => x.RefId).HasMaxLength(100);
        builder.Property(x => x.GatewayMessage).HasMaxLength(500);
    }
}

public class ShipmentConfiguration : IEntityTypeConfiguration<Shipment>
{
    public void Configure(EntityTypeBuilder<Shipment> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TrackingCode).HasMaxLength(80);
        builder.Property(x => x.Status).HasMaxLength(50);
        builder.Property(x => x.Cost).HasPrecision(18, 0);
        builder.Property(x => x.ProviderResponse).HasMaxLength(1000);
    }
}

public class CustomerConfiguration : IEntityTypeConfiguration<Customer>
{
    public void Configure(EntityTypeBuilder<Customer> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.FullName).HasMaxLength(120);
        builder.Property(x => x.Phone).HasMaxLength(20);
        builder.Property(x => x.Email).HasMaxLength(200);
        builder.HasMany(x => x.Addresses).WithOne(x => x.Customer).HasForeignKey(x => x.CustomerId);
        builder.HasMany(x => x.Orders).WithOne(x => x.Customer).HasForeignKey(x => x.CustomerId);
    }
}

public class AddressConfiguration : IEntityTypeConfiguration<Address>
{
    public void Configure(EntityTypeBuilder<Address> builder)
    {
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Title).HasMaxLength(50);
        builder.Property(x => x.Province).HasMaxLength(80);
        builder.Property(x => x.City).HasMaxLength(80);
        builder.Property(x => x.Street).HasMaxLength(400);
        builder.Property(x => x.PostalCode).HasMaxLength(20);
        builder.Property(x => x.Plaque).HasMaxLength(20);
        builder.Property(x => x.Unit).HasMaxLength(20);
    }
}
