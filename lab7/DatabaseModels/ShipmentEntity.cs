namespace DatabaseModels;

public class ShipmentEntity
{
    public int Id { get; set; }
    public int OrderId { get; set; }
    public string CourierInfo { get; set; } = string.Empty;

    public OrderEntity Order { get; set; } = null!;
}
