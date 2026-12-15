namespace Lab6.Logic;

internal class PurchaseOperator(int id, Settings settings, OrderManager manager)
{
    private const int MaxAttempts = 3;

    public event Action<int, Order, int>? CallStarted;
    public event Action<int, Order>? CallMissed;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            (Order? order, int queueLength) = await manager.DequeueAsync(cancellationToken);
            if (order is null)
            {
                return;
            }

            await ProcessOrderAsync(order, queueLength, cancellationToken);
        }
    }

    private async Task ProcessOrderAsync(Order order, int queueLength, CancellationToken cancellationToken)
    {
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            int attempt = order.RegisterAttempt();
            order.Status = OrderStatus.Processing;

            CallStarted?.Invoke(id, order, queueLength);

            bool confirmed = await TryCallAsync(cancellationToken);
            if (confirmed)
            {
                manager.Confirm(id, order);
                return;
            }

            order.Status = OrderStatus.Missed;
            CallMissed?.Invoke(id, order);

            if (attempt >= MaxAttempts)
            {
                manager.Fail(order);
                return;
            }

            if (attempt == MaxAttempts - 1)
            {
                manager.ReturnToQueue(order);
                return;
            }

            // Первый недозвон: оператор сразу повторяет звонок, заказ не возвращается в очередь.
        }
    }

    private async Task<bool> TryCallAsync(CancellationToken cancellationToken)
    {
        bool missed = Random.Shared.Next(100) < settings.MissChancePercent;
        int delay = missed
            ? settings.MissDurationMs
            : settings.CallDurationMs + (int)Random.Shared.NextInt64(settings.CallJitterMs + 1L);

        await Task.Delay(delay, cancellationToken);
        return !missed;
    }
}
