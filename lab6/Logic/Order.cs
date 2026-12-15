using System.Diagnostics;

namespace Lab6.Logic;

internal enum OrderStatus
{
    Created,
    Queued,
    Processing,
    Missed,
    Confirmed,
    Failed
}

internal class Order
{
    public Order(int id)
    {
        Id = id;
        CreatedTimestamp = Stopwatch.GetTimestamp();
    }

    public int Id { get; }

    public long CreatedTimestamp { get; }

    public OrderStatus Status { get; set; } = OrderStatus.Created;

    public int Attempts { get; private set; }

    public int RegisterAttempt() => ++Attempts;
}
