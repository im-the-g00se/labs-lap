using System.Diagnostics;

namespace Lab6.Logic;

internal sealed class Order
{
    public Order(int id, DateTimeOffset createdAt)
    {
        Id = id;
        CreatedAt = createdAt;
        CreatedTimestamp = Stopwatch.GetTimestamp();
    }

    public int Id { get; }

    public DateTimeOffset CreatedAt { get; }

    public long CreatedTimestamp { get; }

    public OrderStatus Status { get; set; } = OrderStatus.Created;

    public int QueueEntries { get; set; }
}
