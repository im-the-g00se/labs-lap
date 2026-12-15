using System.Linq.Expressions;
using DatabaseModels;

namespace Core;

internal static class ShopConverter
{
    public static readonly Expression<Func<CustomerEntity, Customer>> ToCustomer =
        customer => new Customer(customer.Id, customer.Name, customer.Address, customer.Age);

    public static readonly Expression<Func<OrderEntity, Order>> ToOrder =
        order => new Order(order.Id, order.CustomerId, order.Date, order.Price);

    public static readonly Expression<Func<ShipmentEntity, Shipment>> ToShipment =
        shipment => new Shipment(shipment.Id, shipment.OrderId, shipment.CourierInfo);

    public static void CopyTo(Customer customer, CustomerEntity entity)
    {
        entity.Name = customer.Name.Trim();
        entity.Address = customer.Address.Trim();
        entity.Age = customer.Age;
    }

    public static void CopyTo(Order order, OrderEntity entity)
    {
        entity.CustomerId = order.CustomerId;
        entity.Date = order.Date;
        entity.Price = order.Price;
    }
}
