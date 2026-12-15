using System.Diagnostics;
using Lab6.Logic;
using Lab6.Output;

namespace Lab6;

internal static class Simulation
{
    public static async Task<Summary> RunAsync(Settings settings, int operatorCount, SimulationLog log)
    {
        if (operatorCount is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(nameof(operatorCount), "Количество операторов должно быть от 1 до 3.");
        }

        using var cancellation = new CancellationTokenSource();
        int failureReported = 0;
        var generator = new OrderGenerator(settings);
        var manager = new OrderManager();

        generator.OrderCreated += log.OrderCreated;
        generator.OrderCreated += manager.Enqueue;
        generator.Finished += log.GenerationFinished;
        generator.Finished += manager.CompleteGeneration;
        manager.OrderQueued += log.OrderQueued;
        manager.OrderReturned += log.OrderReturned;
        manager.OrderConfirmed += log.OrderConfirmed;
        manager.OrderFailed += log.OrderFailed;

        var operatorTasks = new Task[operatorCount];
        for (int index = 0; index < operatorCount; index++)
        {
            var purchaseOperator = new PurchaseOperator(index + 1, settings, manager);
            purchaseOperator.CallStarted += log.CallStarted;
            purchaseOperator.CallMissed += log.CallMissed;
            operatorTasks[index] = CancelOnFailureAsync(purchaseOperator.RunAsync(cancellation.Token));
        }

        var stopwatch = Stopwatch.StartNew();
        Task generatorTask = CancelOnFailureAsync(generator.RunAsync(cancellation.Token));
        await Task.WhenAll(generatorTask, Task.WhenAll(operatorTasks));
        return manager.GetSummary(stopwatch.Elapsed);

        async Task CancelOnFailureAsync(Task task)
        {
            try
            {
                await task;
            }
            catch
            {
                // Только первая ошибка должна попасть в WhenAll, остальные могут быть следствием отмены.
                if (Interlocked.Exchange(ref failureReported, 1) == 0)
                {
                    cancellation.Cancel();
                    throw;
                }
            }
        }
    }
}
