namespace Core;

public interface IShopFacade
{
    Task<List<Customer>> GetCustomersAsync();
    Task<int> AddCustomerAsync(Customer customer);
    Task UpdateCustomerAsync(Customer customer);
    Task DeleteCustomerAsync(int id);

    Task<List<Order>> GetOrdersAsync();
    Task<int> AddOrderAsync(Order order, string courierInfo);
    Task UpdateOrderAsync(Order order);
    Task DeleteOrderAsync(int id);

    Task<List<Shipment>> GetShipmentsAsync();
    Task UpdateShipmentAsync(int id, string courierInfo);
    Task DeleteShipmentAsync(int id);

    Task<int> GetOrderCountAsync(int customerId);
    Task<string> GetShipmentAddressAsync(int shipmentId);
    Task<double> GetTotalPriceAsync(int customerId);
}
