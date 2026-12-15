namespace Core;

public record Customer(int Id, string Name, string Address, int Age);

public record Order(int Id, int CustomerId, DateTime Date, double Price);

public record Shipment(int Id, int OrderId, string CourierInfo);
