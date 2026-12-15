namespace DatabaseModels;

public class OrderEntity
{
    public int Id { get; set; }
    public int CustomerId { get; set; }
    public DateTime Date { get; set; }
    public double Price { get; set; }

    public CustomerEntity Customer { get; set; } = null!;
    public ShipmentEntity Shipment { get; set; } = null!;
}
