using System.Diagnostics;
using System.Threading.Channels;

namespace Lab6.Logic;

internal class OrderManager
{
    private readonly Channel<Order> _queue = Channel.CreateUnbounded<Order>();
    private readonly object _queueLock = new();
    private bool _generationFinished;
    private int _created;
    private int _confirmed;
    private int _failed;
    private int _maximumQueueLength;
    private TimeSpan _total;

    public event Action<Order, int>? OrderQueued;
    public event Action<Order, int>? OrderReturned;
    public event Action<int, Order>? OrderConfirmed;
    public event Action<Order>? OrderFailed;

    public void Enqueue(Order order) => QueueOrder(order, returned: false);

    public void ReturnToQueue(Order order) => QueueOrder(order, returned: true);

    private void QueueOrder(Order order, bool returned)
    {
        lock (_queueLock)
        {
            if (!_queue.Writer.TryWrite(order))
            {
                throw new InvalidOperationException("Очередь заказов уже закрыта.");
            }

            order.Status = OrderStatus.Queued;
            int queueLength = _queue.Reader.Count;
            _maximumQueueLength = Math.Max(_maximumQueueLength, queueLength);

            if (returned)
            {
                OrderReturned?.Invoke(order, queueLength);
            }
            else
            {
                _created++;
            }

            OrderQueued?.Invoke(order, queueLength);
        }
    }

    public async ValueTask<(Order? Order, int QueueLength)> DequeueAsync(CancellationToken cancellationToken)
    {
        while (await _queue.Reader.WaitToReadAsync(cancellationToken))
        {
            lock (_queueLock)
            {
                if (_queue.Reader.TryRead(out Order? order))
                {
                    return (order, _queue.Reader.Count);
                }
            }
        }

        return (null, 0);
    }

    public void Confirm(int operatorId, Order order)
    {
        TimeSpan duration = Stopwatch.GetElapsedTime(order.CreatedTimestamp);
        lock (_queueLock)
        {
            order.Status = OrderStatus.Confirmed;
            _confirmed++;
            _total += duration;
            OrderConfirmed?.Invoke(operatorId, order);
            CompleteIfFinished();
        }
    }

    public void Fail(Order order)
    {
        lock (_queueLock)
        {
            order.Status = OrderStatus.Failed;
            _failed++;
            OrderFailed?.Invoke(order);
            CompleteIfFinished();
        }
    }

    public void CompleteGeneration()
    {
        lock (_queueLock)
        {
            _generationFinished = true;
            CompleteIfFinished();
        }
    }

    private void CompleteIfFinished()
    {
        if (_generationFinished && _confirmed + _failed == _created)
        {
            _queue.Writer.TryComplete();
        }
    }

    public Summary GetSummary(TimeSpan elapsed) =>
        new(_created, _confirmed, _failed, _maximumQueueLength, _total, elapsed);
}
