using DatabaseModels;

namespace Core;

public class ShopFacade(IShopContext db) : IShopFacade
{
    public List<Customer> GetCustomersList() =>
        db.Customers.OrderBy(customer => customer.Id).Select(ShopConverter.ToCustomer).ToList();

    public List<Order> GetOrdersList() =>
        db.Orders.OrderBy(order => order.Id).Select(ShopConverter.ToOrder).ToList();

    public List<Shipment> GetShipmentsList() =>
        db.Shipments.OrderBy(shipment => shipment.Id).Select(ShopConverter.ToShipment).ToList();

    public int AddCustomer(Customer customer)
    {
        ValidateCustomer(customer);
        var entity = new CustomerEntity();
        ShopConverter.CopyTo(customer, entity);
        db.Customers.Add(entity);
        db.SaveChanges();
        return entity.Id;
    }

    public void UpdateCustomer(Customer customer)
    {
        ValidateCustomer(customer);
        var entity = GetCustomer(customer.Id);
        ShopConverter.CopyTo(customer, entity);
        db.SaveChanges();
    }

    public void DeleteCustomer(int id)
    {
        var customer = GetCustomer(id);
        db.Customers.Remove(customer);
        db.SaveChanges();
    }

    public int AddOrder(Order order, string courierInfo)
    {
        ValidateText(courierInfo, "сведения о курьере");
        ValidateOrder(order);
        var entity = new OrderEntity
        {
            Shipment = new ShipmentEntity { CourierInfo = courierInfo.Trim() }
        };
        ShopConverter.CopyTo(order, entity);
        db.Orders.Add(entity);
        db.SaveChanges();
        return entity.Id;
    }

    public void UpdateOrder(Order order)
    {
        ValidateOrder(order);
        var entity = GetOrder(order.Id);
        ShopConverter.CopyTo(order, entity);
        db.SaveChanges();
    }

    public void DeleteOrder(int id)
    {
        var order = GetOrder(id);
        db.Orders.Remove(order);
        db.SaveChanges();
    }

    public void UpdateShipment(int id, string courierInfo)
    {
        ValidateText(courierInfo, "сведения о курьере");
        var shipment = db.Shipments.SingleOrDefault(s => s.Id == id)
            ?? throw new ShopException($"Доставка с номером {id} не найдена.");

        shipment.CourierInfo = courierInfo.Trim();
        db.SaveChanges();
    }

    public void DeleteShipment(int id)
    {
        var order = db.Shipments
            .Where(shipment => shipment.Id == id)
            .Select(shipment => shipment.Order)
            .SingleOrDefault()
            ?? throw new ShopException($"Доставка с номером {id} не найдена.");

        db.Orders.Remove(order);
        db.SaveChanges();
    }

    public int GetOrderCount(int customerId)
    {
        return db.Customers
            .Where(customer => customer.Id == customerId)
            .Select(customer => (int?)db.Orders.Count(order => order.CustomerId == customer.Id))
            .SingleOrDefault()
            ?? throw new ShopException($"Покупатель с номером {customerId} не найден.");
    }

    public string GetShipmentAddress(int shipmentId)
    {
        return db.Shipments
            .Where(shipment => shipment.Id == shipmentId)
            .Select(shipment => shipment.Order.Customer.Address)
            .SingleOrDefault()
            ?? throw new ShopException($"Доставка с номером {shipmentId} не найдена.");
    }

    public double GetTotalPrice(int customerId)
    {
        return db.Customers
            .Where(customer => customer.Id == customerId)
            .Select(customer => (double?)db.Orders
                .Where(order => order.CustomerId == customer.Id)
                .Sum(order => order.Price))
            .SingleOrDefault()
            ?? throw new ShopException($"Покупатель с номером {customerId} не найден.");
    }

    private CustomerEntity GetCustomer(int id) =>
        db.Customers.SingleOrDefault(customer => customer.Id == id)
        ?? throw new ShopException($"Покупатель с номером {id} не найден.");

    private OrderEntity GetOrder(int id) =>
        db.Orders.SingleOrDefault(order => order.Id == id)
        ?? throw new ShopException($"Заказ с номером {id} не найден.");

    private static void ValidateCustomer(Customer customer)
    {
        ValidateText(customer.Name, "имя покупателя");
        ValidateText(customer.Address, "адрес покупателя");
        if (customer.Age < 0)
            throw new ShopException("Возраст не может быть отрицательным.");
    }

    private void ValidateOrder(Order order)
    {
        if (!double.IsFinite(order.Price) || order.Price < 0)
            throw new ShopException("Стоимость заказа должна быть конечным неотрицательным числом.");
        if (Math.Round(order.Price, 2) != order.Price)
            throw new ShopException("В стоимости заказа допускается не более двух знаков после запятой.");
        if (order.Date.Kind != DateTimeKind.Unspecified)
            throw new ShopException("Укажите дату заказа без часового пояса.");
        if (!db.Customers.Any(customer => customer.Id == order.CustomerId))
            throw new ShopException($"Покупатель с номером {order.CustomerId} не найден.");
    }

    private static void ValidateText(string text, string field)
    {
        if (string.IsNullOrWhiteSpace(text))
            throw new ShopException($"Укажите {field}.");
        if (text.Any(char.IsControl))
            throw new ShopException($"Укажите {field} без управляющих символов.");
    }
}
