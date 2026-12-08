namespace Lab6.Logic;

internal sealed class OrderGenerator
{
    public event EventHandler<Order>? OrderCreated;

    public async Task GenerateAsync(int orderCount, int baseIntervalMilliseconds, int maxRandomDelayMilliseconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(orderCount, 10);
        ArgumentOutOfRangeException.ThrowIfNegative(baseIntervalMilliseconds);
        ArgumentOutOfRangeException.ThrowIfNegative(maxRandomDelayMilliseconds);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(maxRandomDelayMilliseconds, int.MaxValue - baseIntervalMilliseconds);

        for (int index = 0; index < orderCount; index++)
        {
            if (index > 0)
            {
                int randomDelay = maxRandomDelayMilliseconds == 0 ? 0 : (int)Random.Shared.NextInt64(maxRandomDelayMilliseconds + 1L);

                await Task.Delay(baseIntervalMilliseconds + randomDelay);
            }

            var order = new Order(index + 1, DateTimeOffset.Now);
            OrderCreated?.Invoke(this, order);
        }
    }
}
