namespace Core;

public interface IShopFacade
{
    List<Customer> GetCustomersList();
    int AddCustomer(Customer customer);
    void UpdateCustomer(Customer customer);
    void DeleteCustomer(int id);

    List<Order> GetOrdersList();
    int AddOrder(Order order, string courierInfo);
    void UpdateOrder(Order order);
    void DeleteOrder(int id);

    List<Shipment> GetShipmentsList();
    void UpdateShipment(int id, string courierInfo);
    void DeleteShipment(int id);

    int GetOrderCount(int customerId);
    string GetShipmentAddress(int shipmentId);
    double GetTotalPrice(int customerId);
}
