using Lab6.Logic;

namespace Lab6.Output;

internal sealed class SimulationLog : IDisposable
{
    private readonly StreamWriter _file;
    private readonly object _writeLock = new();

    public SimulationLog(string path)
    {
        _file = new StreamWriter(path, append: false);
    }

    public void ReportOrderCreated(object? sender, Order order) => WriteLine(
        $"{order.CreatedAt:HH:mm:ss.fff} - Создан заказ #{order.Id} ({order.Status}).");

    public void ReportOrderQueued(Order order, int queuedCount) => WriteLine(
        $"{DateTimeOffset.Now:HH:mm:ss.fff} - Заказ #{order.Id} поставлен в очередь. " +
        $"В очереди сейчас: {queuedCount}.");

    public void ReportOrderStarted(int workerId, Order order, int queuedCount) => WriteLine(
        $"{DateTimeOffset.Now:HH:mm:ss.fff} - Сотрудник #{workerId} начал обработку заказа #{order.Id}. " +
        $"В очереди сейчас: {queuedCount}.");

    public void ReportOrderCompleted(int workerId, Order order) => WriteLine(
        $"{DateTimeOffset.Now:HH:mm:ss.fff} - Сотрудник #{workerId} передал заказ #{order.Id} в доставку.");

    public void ReportOrderDelayed(int workerId, Order order, int extraMilliseconds) => WriteLine(
        $"{DateTimeOffset.Now:HH:mm:ss.fff} - Сотрудник #{workerId} продлил сборку заказа #{order.Id} на {extraMilliseconds} мс.");

    public void ReportOrderDamaged(int workerId, Order order) => WriteLine(
        $"{DateTimeOffset.Now:HH:mm:ss.fff} - Сотрудник #{workerId} обнаружил повреждение заказа #{order.Id}.");

    public void ReportOrderCancelled(Order order) => WriteLine(
        $"{DateTimeOffset.Now:HH:mm:ss.fff} - Заказ #{order.Id} отменён после повторного повреждения.");

    public void ReportStatistics(SimulationStatistics statistics, TimeSpan simulationDuration)
    {
        WriteLine("Итоговая статистика");
        WriteLine($"Создано заказов: {statistics.CreatedOrders}");
        WriteLine($"Выполнено заказов: {statistics.CompletedOrders}");
        WriteLine($"Отменено заказов: {statistics.CancelledOrders}");
        WriteLine($"Суммарное полное время выполненных заказов: {statistics.TotalCompletionTime.TotalMilliseconds:F2} мс");
        WriteLine(statistics.AverageCompletionTime is TimeSpan average
            ? $"Среднее полное время выполненного заказа: {average.TotalMilliseconds:F2} мс"
            : "Среднее полное время выполненного заказа: — (нет выполненных заказов)");
        WriteLine($"Максимальная длина очереди: {statistics.MaximumQueueLength}");
        WriteLine($"Длительность симуляции: {simulationDuration.TotalMilliseconds:F2} мс");
    }

    public void Dispose() => _file.Dispose();

    private void WriteLine(string message)
    {
        lock (_writeLock)
        {
            _file.WriteLine(message);
            Console.WriteLine(message);
        }
    }
}
