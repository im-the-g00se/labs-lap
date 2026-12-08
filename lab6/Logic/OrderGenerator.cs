namespace Lab6.Logic;

internal sealed class OrderGenerator
{
    private readonly Settings _settings;

    public OrderGenerator(Settings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
    }

    public event Action<Order>? OrderCreated;

    public event Action? Finished;

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        for (int index = 0; index < _settings.OrderCount; index++)
        {
            if (index > 0)
            {
                int jitter = (int)Random.Shared.NextInt64(_settings.GenerationJitterMs + 1L);
                await Task.Delay(_settings.GenerationIntervalMs + jitter, cancellationToken).ConfigureAwait(false);
            }

            cancellationToken.ThrowIfCancellationRequested();

            OrderCreated?.Invoke(new Order(index + 1));
        }

        cancellationToken.ThrowIfCancellationRequested();

        Finished?.Invoke();
    }
}
