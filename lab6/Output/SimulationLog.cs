using Lab6.Logic;

namespace Lab6.Output;

internal sealed class SimulationLog : IDisposable
{
    private readonly StreamWriter _file;
    private readonly object _writeLock = new();

    public SimulationLog(string path)
    {
        _file = new StreamWriter(path, append: false) { AutoFlush = true };
    }

    public void Header(Settings settings, int operatorCount)
    {
        WriteLine("Настройки симуляции:");
        WriteLine($"  Количество заказов: {settings.OrderCount}");
        WriteLine($"  Интервал генерации: {settings.GenerationIntervalMs} мс{FormatJitter(settings.GenerationJitterMs)}");
        WriteLine($"  Длительность звонка: {settings.CallDurationMs} мс{FormatJitter(settings.CallJitterMs)}");
        WriteLine($"  Вероятность недозвона: {settings.MissChancePercent}%");
        WriteLine($"  Длительность недозвона: {settings.MissDurationMs} мс");
        WriteLine($"  Количество операторов: {operatorCount}");
    }

    public void OrderCreated(Order order) => WriteEvent($"Создан заказ #{order.Id}.");

    public void OrderQueued(Order order, int queueLength) => WriteEvent(
        $"Заказ #{order.Id} поставлен в очередь. В очереди сейчас: {queueLength}.");

    public void CallStarted(int operatorId, Order order, int queueLength) => WriteEvent(
        $"Оператор #{operatorId} начал звонок по заказу #{order.Id} " +
        $"(попытка {order.Attempts}). В очереди при изъятии: {queueLength}.");

    public void CallMissed(int operatorId, Order order) => WriteEvent(
        $"Оператор #{operatorId} не дозвонился по заказу #{order.Id} (попытка {order.Attempts}).");

    public void OrderReturned(Order order, int queueLength) => WriteEvent(
        $"Заказ #{order.Id} возвращён в очередь. В очереди сейчас: {queueLength}.");

    public void OrderConfirmed(int operatorId, Order order) => WriteEvent(
        $"Оператор #{operatorId} подтвердил заказ #{order.Id}. Заказ передан на склад.");

    public void OrderFailed(Order order) => WriteEvent($"Заказ #{order.Id} окончательно провален.");

    public void GenerationFinished() => WriteEvent("Генерация заказов завершена.");

    public void Finish(Summary summary)
    {
        WriteLine(string.Empty);
        WriteLine("Итоговая статистика:");
        WriteLine($"  Создано заказов: {summary.Created}");
        WriteLine($"  Подтверждено заказов: {summary.Confirmed}");
        WriteLine($"  Провалено заказов: {summary.Failed}");
        WriteLine($"  Максимальная длина очереди: {summary.MaxQueue}");
        WriteLine($"  Суммарное полное время подтверждённых заказов: {FormatDuration(summary.Total)}");
        WriteLine($"  Среднее полное время подтверждённого заказа: {FormatDuration(summary.Average)}");
        WriteLine($"  Длительность симуляции: {FormatDuration(summary.Elapsed)}");
    }

    public void Dispose() => _file.Dispose();

    private static string FormatJitter(int jitterMs) =>
        jitterMs == 0 ? string.Empty : $" + случайная добавка до {jitterMs} мс";

    private static string FormatDuration(TimeSpan duration) =>
        duration == TimeSpan.Zero ? "0 мс" : $"{duration.TotalMilliseconds:F2} мс";

    private void WriteEvent(string message)
    {
        lock (_writeLock)
        {
            WriteLine($"{DateTimeOffset.Now:HH:mm:ss.fff} - {message}");
        }
    }

    private void WriteLine(string line)
    {
        _file.WriteLine(line);
        Console.WriteLine(line);
    }
}
