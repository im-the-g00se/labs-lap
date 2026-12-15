using DatabaseModels;
using Microsoft.EntityFrameworkCore;

namespace Core;

public sealed class ShopFacade(IShopContext db) : IShopFacade
{
    public Task<List<Customer>> GetCustomersAsync() =>
        db.Customers.OrderBy(customer => customer.Id).Select(ShopConverter.ToCustomer).ToListAsync();

    public Task<List<Order>> GetOrdersAsync() =>
        db.Orders.OrderBy(order => order.Id).Select(ShopConverter.ToOrder).ToListAsync();

    public Task<List<Shipment>> GetShipmentsAsync() =>
        db.Shipments.OrderBy(shipment => shipment.Id).Select(ShopConverter.ToShipment).ToListAsync();

    public async Task<int> AddCustomerAsync(Customer customer)
    {
        if (customer.Id != 0)
            throw new ShopException("Идентификатор нового покупателя назначается автоматически.");

        ValidateCustomer(customer);
        var entity = new CustomerEntity();
        ShopConverter.CopyTo(customer, entity);
        await db.Customers.AddAsync(entity);
        await db.SaveChangesAsync();
        return entity.Id;
    }

    public async Task UpdateCustomerAsync(Customer customer)
    {
        ValidateCustomer(customer);
        var entity = await GetCustomerAsync(customer.Id);
        ShopConverter.CopyTo(customer, entity);
        await db.SaveChangesAsync();
    }

    public async Task DeleteCustomerAsync(int id)
    {
        var customer = await GetCustomerAsync(id);
        db.Customers.Remove(customer);
        await db.SaveChangesAsync();
    }

    public async Task<int> AddOrderAsync(Order order, string courierInfo)
    {
        if (order.Id != 0)
            throw new ShopException("Идентификатор нового заказа назначается автоматически.");

        ValidateCourierInfo(courierInfo);
        await ValidateOrderAsync(order);
        var entity = new OrderEntity
        {
            Shipment = new ShipmentEntity { CourierInfo = courierInfo.Trim() }
        };
        ShopConverter.CopyTo(order, entity);
        await db.Orders.AddAsync(entity);
        await db.SaveChangesAsync();
        return entity.Id;
    }

    public async Task UpdateOrderAsync(Order order)
    {
        await ValidateOrderAsync(order);
        var entity = await GetOrderAsync(order.Id);
        ShopConverter.CopyTo(order, entity);
        await db.SaveChangesAsync();
    }

    public async Task DeleteOrderAsync(int id)
    {
        var order = await GetOrderAsync(id);
        db.Orders.Remove(order);
        await db.SaveChangesAsync();
    }

    public async Task UpdateShipmentAsync(int id, string courierInfo)
    {
        ValidateCourierInfo(courierInfo);
        var shipment = await db.Shipments.SingleOrDefaultAsync(s => s.Id == id)
            ?? throw new ShopException($"Доставка с номером {id} не найдена.");

        shipment.CourierInfo = courierInfo.Trim();
        await db.SaveChangesAsync();
    }

    public async Task DeleteShipmentAsync(int id)
    {
        var order = await db.Shipments
            .Where(shipment => shipment.Id == id)
            .Select(shipment => shipment.Order)
            .SingleOrDefaultAsync()
            ?? throw new ShopException($"Доставка с номером {id} не найдена.");

        db.Orders.Remove(order);
        await db.SaveChangesAsync();
    }

    public async Task<int> GetOrderCountAsync(int customerId)
    {
        return await db.Customers
            .Where(customer => customer.Id == customerId)
            .Select(customer => (int?)db.Orders.Count(order => order.CustomerId == customer.Id))
            .SingleOrDefaultAsync()
            ?? throw new ShopException($"Покупатель с номером {customerId} не найден.");
    }

    public async Task<string> GetShipmentAddressAsync(int shipmentId)
    {
        return await db.Shipments
            .Where(shipment => shipment.Id == shipmentId)
            .Select(shipment => shipment.Order.Customer.Address)
            .SingleOrDefaultAsync()
            ?? throw new ShopException($"Доставка с номером {shipmentId} не найдена.");
    }

    public async Task<double> GetTotalPriceAsync(int customerId)
    {
        return await db.Customers
            .Where(customer => customer.Id == customerId)
            .Select(customer => (double?)db.Orders
                .Where(order => order.CustomerId == customer.Id)
                .Sum(order => order.Price))
            .SingleOrDefaultAsync()
            ?? throw new ShopException($"Покупатель с номером {customerId} не найден.");
    }

    private async Task<CustomerEntity> GetCustomerAsync(int id) =>
        await db.Customers.SingleOrDefaultAsync(customer => customer.Id == id)
        ?? throw new ShopException($"Покупатель с номером {id} не найден.");

    private async Task<OrderEntity> GetOrderAsync(int id) =>
        await db.Orders.SingleOrDefaultAsync(order => order.Id == id)
        ?? throw new ShopException($"Заказ с номером {id} не найден.");

    private static void ValidateCustomer(Customer customer)
    {
        if (string.IsNullOrWhiteSpace(customer.Name))
            throw new ShopException("Укажите имя покупателя.");
        if (string.IsNullOrWhiteSpace(customer.Address))
            throw new ShopException("Укажите адрес покупателя.");
        if (customer.Age < 0)
            throw new ShopException("Возраст не может быть отрицательным.");
    }

    private async Task ValidateOrderAsync(Order order)
    {
        if (!double.IsFinite(order.Price) || order.Price < 0)
            throw new ShopException("Стоимость заказа должна быть конечным неотрицательным числом.");
        if (Math.Round(order.Price, 2) != order.Price)
            throw new ShopException("В стоимости заказа допускается не более двух знаков после запятой.");
        if (order.Date.Kind != DateTimeKind.Unspecified)
            throw new ShopException("Укажите дату заказа без часового пояса.");
        if (!await db.Customers.AnyAsync(customer => customer.Id == order.CustomerId))
            throw new ShopException($"Покупатель с номером {order.CustomerId} не найден.");
    }

    private static void ValidateCourierInfo(string courierInfo)
    {
        if (string.IsNullOrWhiteSpace(courierInfo))
            throw new ShopException("Укажите сведения о курьере.");
    }
}
