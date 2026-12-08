using System.Diagnostics;
using System.Threading.Channels;

namespace Lab6.Logic;

internal sealed class OrderManager
{
    private const int MaxQueueEntries = 2;

    private readonly Channel<Order> _queue = Channel.CreateUnbounded<Order>();
    private readonly object _queueLock = new();
    private bool _generationCompleted;
    private int _createdOrders;
    private int _completedOrders;
    private int _cancelledOrders;
    private TimeSpan _totalCompletionTime;
    private int _maximumQueueLength;

    public event Action<Order, int>? OrderQueued;

    public event Action<int, Order, int>? OrderTaken;

    public event Action<Order>? OrderCancelled;

    public void HandleOrderCreated(object? sender, Order order)
    {
        lock (_queueLock)
        {
            Enqueue(order);
        }
    }

    public async IAsyncEnumerable<Order> ReadOrdersAsync(int workerId)
    {
        while (await _queue.Reader.WaitToReadAsync())
        {
            Order? order;

            lock (_queueLock)
            {
                if (!_queue.Reader.TryRead(out order))
                {
                    continue;
                }

                order.Status = OrderStatus.Processing;
                OrderTaken?.Invoke(workerId, order, _queue.Reader.Count);
            }

            yield return order;
        }
    }

    public void ReturnDamagedOrder(Order order)
    {
        lock (_queueLock)
        {
            if (order.QueueEntries < MaxQueueEntries)
            {
                Enqueue(order);
                return;
            }

            order.Status = OrderStatus.Cancelled;
            _cancelledOrders++;
            OrderCancelled?.Invoke(order);
            CompleteIfFinished();
        }
    }

    public void CompleteOrder(Order order)
    {
        lock (_queueLock)
        {
            order.Status = OrderStatus.Completed;
            _completedOrders++;
            _totalCompletionTime += Stopwatch.GetElapsedTime(order.CreatedTimestamp);
            CompleteIfFinished();
        }
    }

    public void CompleteGeneration()
    {
        lock (_queueLock)
        {
            _generationCompleted = true;
            CompleteIfFinished();
        }
    }

    public void Abort(Exception error) => _queue.Writer.TryComplete(error);

    public SimulationStatistics GetStatistics()
    {
        lock (_queueLock)
        {
            return new SimulationStatistics(
                _createdOrders,
                _completedOrders,
                _cancelledOrders,
                _totalCompletionTime,
                _maximumQueueLength);
        }
    }

    private void Enqueue(Order order)
    {
        if (!_queue.Writer.TryWrite(order))
        {
            throw new InvalidOperationException("Очередь заказов уже закрыта.");
        }

        if (order.QueueEntries == 0)
        {
            _createdOrders++;
        }

        order.QueueEntries++;
        order.Status = OrderStatus.Queued;
        int queuedCount = _queue.Reader.Count;
        _maximumQueueLength = Math.Max(_maximumQueueLength, queuedCount);
        OrderQueued?.Invoke(order, queuedCount);
    }

    private void CompleteIfFinished()
    {
        if (_generationCompleted && _completedOrders + _cancelledOrders == _createdOrders)
        {
            _queue.Writer.TryComplete();
        }
    }
}
