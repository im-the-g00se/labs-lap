using Core;
using DatabaseModels;
using Microsoft.EntityFrameworkCore;

namespace DatabaseContext;

public class ShopDbContext : DbContext, IShopContext
{
    public DbSet<CustomerEntity> Customers => Set<CustomerEntity>();
    public DbSet<OrderEntity> Orders => Set<OrderEntity>();
    public DbSet<ShipmentEntity> Shipments => Set<ShipmentEntity>();

    protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
    {
        var connectionString = Environment.GetEnvironmentVariable("LAB7_CONNECTION_STRING")
            ?? "Host=127.0.0.1;Port=5437;Database=lab7;Username=lab7;Password=lab7";
        optionsBuilder.UseNpgsql(connectionString);
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        var orders = modelBuilder.Entity<OrderEntity>();
        orders.Property(order => order.Date).HasColumnType("timestamp without time zone");

        orders.HasOne(order => order.Customer)
            .WithMany()
            .HasForeignKey(order => order.CustomerId);

        orders.HasOne(order => order.Shipment)
            .WithOne(shipment => shipment.Order)
            .HasForeignKey<ShipmentEntity>(shipment => shipment.OrderId);
    }
}
