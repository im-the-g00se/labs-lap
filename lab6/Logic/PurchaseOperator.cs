using System.Diagnostics;

namespace Lab6.Logic;

internal sealed class PurchaseOperator
{
    private const int MaxAttempts = 3;

    private readonly int _id;
    private readonly Settings _settings;
    private readonly OrderManager _manager;
    private readonly Action<SimulationEvent> _publish;
    private readonly Action<TimeSpan> _recordConfirmedTime;
    private readonly Action<Order, int, int> _returnToQueue;

    public PurchaseOperator(
        int id,
        Settings settings,
        OrderManager manager,
        Action<SimulationEvent> publish,
        Action<TimeSpan> recordConfirmedTime,
        Action<Order, int, int> returnToQueue)
    {
        _id = id;
        _settings = settings;
        _manager = manager;
        _publish = publish;
        _recordConfirmedTime = recordConfirmedTime;
        _returnToQueue = returnToQueue;
    }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            (Order? order, int queueLength) = await _manager.DequeueAsync(cancellationToken).ConfigureAwait(false);
            if (order is null)
            {
                return;
            }

            await ProcessOrderAsync(order, queueLength, cancellationToken).ConfigureAwait(false);
        }
    }

    private async Task ProcessOrderAsync(Order order, int queueLength, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int attempt = order.NextAttempt;
            order.RegisterAttempt();
            order.Status = OrderStatus.Processing;

            _publish(new SimulationEvent(EventKind.Started, order.Id, _id, attempt, queueLength));

            bool confirmed = await TryCallAsync(cancellationToken).ConfigureAwait(false);
            if (confirmed)
            {
                order.Status = OrderStatus.Confirmed;
                _recordConfirmedTime(Stopwatch.GetElapsedTime(order.CreatedTimestamp));
                _publish(new SimulationEvent(EventKind.Confirmed, order.Id, _id, attempt));
                return;
            }

            order.Status = OrderStatus.Missed;
            _publish(new SimulationEvent(EventKind.Missed, order.Id, _id, attempt));

            if (attempt >= MaxAttempts)
            {
                order.Status = OrderStatus.Failed;
                _publish(new SimulationEvent(EventKind.Failed, order.Id, _id, attempt));
                return;
            }

            if (attempt == MaxAttempts - 1)
            {
                _returnToQueue(order, _id, attempt);
                return;
            }

            // Первый недозвон: оператор сразу повторяет звонок, заказ не возвращается в очередь.
        }
    }

    private async Task<bool> TryCallAsync(CancellationToken cancellationToken)
    {
        bool missed = Random.Shared.Next(100) < _settings.MissChancePercent;
        int delay = missed
            ? _settings.MissDurationMs
            : _settings.CallDurationMs + (int)Random.Shared.NextInt64(_settings.CallJitterMs + 1L);

        await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
        return !missed;
    }
}
