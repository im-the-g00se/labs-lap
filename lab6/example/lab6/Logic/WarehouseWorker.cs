namespace Lab6.Logic;

internal sealed class WarehouseWorker(int id)
{
    public event Action<int, Order>? OrderCompleted;
    public event Action<int, Order, int>? OrderDelayed;
    public event Action<int, Order>? OrderDamaged;

    public async Task ProcessOrdersAsync(OrderManager manager, SimulationSettings settings)
    {
        try
        {
            await foreach (Order order in manager.ReadOrdersAsync(id))
            {
                int maxRandomDelayMilliseconds = settings.MaxProcessingRandomDelayMilliseconds;
                int randomDelay = maxRandomDelayMilliseconds == 0
                    ? 0 : (int)Random.Shared.NextInt64(maxRandomDelayMilliseconds + 1L);

                await Task.Delay(settings.ProcessingMilliseconds + randomDelay);

                int extraChance = settings.ExtraProcessingChancePercent;
                int incidentChance = extraChance + settings.DamageChancePercent;
                int roll = incidentChance == 0 ? 100 : Random.Shared.Next(100);
                if (roll < extraChance)
                {
                    OrderDelayed?.Invoke(id, order, settings.ExtraProcessingMilliseconds);
                    await Task.Delay(settings.ExtraProcessingMilliseconds);
                }
                else if (roll < incidentChance)
                {
                    OrderDamaged?.Invoke(id, order);
                    manager.ReturnDamagedOrder(order);
                    continue;
                }

                manager.CompleteOrder(order);
                OrderCompleted?.Invoke(id, order);
            }
        }
        catch (Exception error)
        {
            manager.Abort(error);
            throw;
        }
    }
}
