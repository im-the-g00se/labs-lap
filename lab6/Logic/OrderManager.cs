using System.Threading.Channels;

namespace Lab6.Logic;

internal sealed class OrderManager
{
    private readonly Channel<Order> _queue = Channel.CreateUnbounded<Order>();
    private readonly object _queueLock = new();
    private int _queuedCount;
    private int _maximumQueueLength;

    public int MaxQueue
    {
        get
        {
            lock (_queueLock)
            {
                return _maximumQueueLength;
            }
        }
    }

    public int Enqueue(Order order)
    {
        lock (_queueLock)
        {
            if (!_queue.Writer.TryWrite(order))
            {
                throw new InvalidOperationException("Очередь заказов уже закрыта.");
            }

            order.Status = OrderStatus.Queued;
            int queueLength = ++_queuedCount;
            _maximumQueueLength = Math.Max(_maximumQueueLength, queueLength);
            return queueLength;
        }
    }

    public async ValueTask<(Order? Order, int QueueLength)> DequeueAsync(CancellationToken cancellationToken)
    {
        while (await _queue.Reader.WaitToReadAsync(cancellationToken).ConfigureAwait(false))
        {
            lock (_queueLock)
            {
                if (_queue.Reader.TryRead(out Order? order))
                {
                    return (order, --_queuedCount);
                }
            }
        }

        return (null, 0);
    }

    public void Complete()
    {
        lock (_queueLock)
        {
            _queue.Writer.TryComplete();
        }
    }
}
