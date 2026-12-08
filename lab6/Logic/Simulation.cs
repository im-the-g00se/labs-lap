using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace Lab6.Logic;

internal sealed class Simulation
{
    private readonly Settings _settings;
    private readonly OrderManager _manager = new();
    private readonly OrderGenerator _generator;
    private readonly object _eventLock = new();
    private readonly object _stateLock = new();

    private TaskCompletionSource? _allOrdersFinished;
    private CancellationTokenSource? _cancellation;
    private Exception? _failure;
    private int _created;
    private int _confirmed;
    private int _failed;
    private long _totalTicks;
    private int _pending;
    private bool _generationFinished;

    public Simulation(Settings settings)
    {
        ArgumentNullException.ThrowIfNull(settings);
        _settings = settings;
        _generator = new OrderGenerator(settings);
        _generator.OrderCreated += OnOrderCreated;
        _generator.Finished += OnGenerationFinished;
    }

    public event Action<SimulationEvent>? Changed;

    public async Task<Summary> RunAsync(int operatorCount)
    {
        if (operatorCount is < 1 or > 3)
        {
            throw new ArgumentOutOfRangeException(
                nameof(operatorCount),
                operatorCount,
                "Количество операторов должно быть от 1 до 3.");
        }

        _allOrdersFinished = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        using var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;

        Task[] tasks = new Task[operatorCount + 1];
        for (int index = 0; index < operatorCount; index++)
        {
            var purchaseOperator = new PurchaseOperator(
                index + 1,
                _settings,
                _manager,
                Publish,
                RecordConfirmedTime,
                ReturnToQueue);
            tasks[index] = purchaseOperator.RunAsync(cancellation.Token);
        }

        var stopwatch = Stopwatch.StartNew();
        Task generatorTask = _generator.RunAsync(cancellation.Token);
        tasks[operatorCount] = generatorTask;

        foreach (Task task in tasks)
        {
            Watch(task);
        }

        try
        {
            await generatorTask.ConfigureAwait(false);
            await _allOrdersFinished.Task.WaitAsync(cancellation.Token).ConfigureAwait(false);
            _manager.Complete();
            await Task.WhenAll(tasks).ConfigureAwait(false);
        }
        catch
        {
            cancellation.Cancel();
            _manager.Complete();

            try
            {
                await Task.WhenAll(tasks).ConfigureAwait(false);
            }
            catch
            {
                // Исходная ошибка сохраняется отдельно.
            }

            if (_failure is { } failure)
            {
                ExceptionDispatchInfo.Capture(failure).Throw();
            }

            throw;
        }
        finally
        {
            stopwatch.Stop();
            _cancellation = null;
        }

        return new Summary(
            _created,
            _confirmed,
            _failed,
            _manager.MaxQueue,
            TimeSpan.FromTicks(Interlocked.Read(ref _totalTicks)),
            stopwatch.Elapsed);
    }

    private void OnOrderCreated(Order order)
    {
        lock (_eventLock)
        {
            Publish(new SimulationEvent(EventKind.Created, order.Id));
            int queueLength = _manager.Enqueue(order);
            Publish(new SimulationEvent(EventKind.Queued, order.Id, QueueLength: queueLength));
        }
    }

    private void ReturnToQueue(Order order, int operatorId, int attempt)
    {
        lock (_eventLock)
        {
            int queueLength = _manager.Enqueue(order);
            Publish(new SimulationEvent(EventKind.Returned, order.Id, operatorId, attempt, queueLength));
            Publish(new SimulationEvent(EventKind.Queued, order.Id, operatorId, attempt, queueLength));
        }
    }

    private void OnGenerationFinished()
    {
        Publish(new SimulationEvent(EventKind.GenerationFinished));

        lock (_stateLock)
        {
            _generationFinished = true;
            CompleteIfAllOrdersFinished();
        }
    }

    private void Publish(SimulationEvent entry)
    {
        Track(entry);

        try
        {
            lock (_eventLock)
            {
                Changed?.Invoke(entry);
            }
        }
        catch (Exception error)
        {
            RecordFailure(error);
            throw;
        }
    }

    private void Track(SimulationEvent entry)
    {
        switch (entry.Kind)
        {
            case EventKind.Created:
                Interlocked.Increment(ref _created);
                lock (_stateLock)
                {
                    _pending++;
                }
                break;

            case EventKind.Confirmed:
                Interlocked.Increment(ref _confirmed);
                MarkTerminal();
                break;

            case EventKind.Failed:
                Interlocked.Increment(ref _failed);
                MarkTerminal();
                break;
        }
    }

    private void MarkTerminal()
    {
        lock (_stateLock)
        {
            _pending--;
            CompleteIfAllOrdersFinished();
        }
    }

    private void CompleteIfAllOrdersFinished()
    {
        // Вызывается под _stateLock.
        if (_generationFinished && _pending == 0)
        {
            _allOrdersFinished?.TrySetResult();
        }
    }

    private void RecordConfirmedTime(TimeSpan elapsed) =>
        Interlocked.Add(ref _totalTicks, elapsed.Ticks);

    private void Watch(Task task)
    {
        _ = task.ContinueWith(
            static (completed, state) =>
            {
                if (completed.IsFaulted && completed.Exception is not null)
                {
                    var simulation = (Simulation)state!;
                    simulation.RecordFailure(completed.Exception.InnerException ?? completed.Exception);
                }
            },
            this,
            CancellationToken.None,
            TaskContinuationOptions.ExecuteSynchronously,
            TaskScheduler.Default);
    }

    private void RecordFailure(Exception error)
    {
        Interlocked.CompareExchange(ref _failure, error, null);

        try
        {
            _cancellation?.Cancel();
        }
        catch (ObjectDisposedException)
        {
            // Симуляция уже завершилась.
        }
    }
}
