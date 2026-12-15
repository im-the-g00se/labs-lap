using DatabaseModels;
using Microsoft.EntityFrameworkCore;

namespace Core;

public interface IShopContext
{
    DbSet<CustomerEntity> Customers { get; }
    DbSet<OrderEntity> Orders { get; }
    DbSet<ShipmentEntity> Shipments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
