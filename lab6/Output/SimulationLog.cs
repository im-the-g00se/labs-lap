using Lab6.Logic;

namespace Lab6.Output;

internal sealed class SimulationLog : IDisposable
{
    private readonly StreamWriter _file;
    private readonly object _writeLock = new();
    private bool _headerWritten;
    private bool _disposed;

    public SimulationLog(string path)
    {
        _file = new StreamWriter(path, append: false) { AutoFlush = true };
    }

    public void Header(Settings settings, int operatorCount)
    {
        ArgumentNullException.ThrowIfNull(settings);

        lock (_writeLock)
        {
            if (_headerWritten)
            {
                return;
            }

            _headerWritten = true;
            WriteRawLine("Настройки симуляции:");
            WriteRawLine($"  Количество заказов: {settings.OrderCount}");
            WriteRawLine($"  Интервал генерации: {settings.GenerationIntervalMs} мс{FormatJitter(settings.GenerationJitterMs)}");
            WriteRawLine($"  Длительность звонка: {settings.CallDurationMs} мс{FormatJitter(settings.CallJitterMs)}");
            WriteRawLine($"  Вероятность недозвона: {settings.MissChancePercent}%");
            WriteRawLine($"  Длительность недозвона: {settings.MissDurationMs} мс");
            WriteRawLine($"  Количество операторов: {operatorCount}");
        }
    }

    public void Write(SimulationEvent entry)
    {
        string message = entry.Kind switch
        {
            EventKind.Created => $"Создан заказ #{entry.OrderId}.",
            EventKind.Queued => $"Заказ #{entry.OrderId} поставлен в очередь. В очереди сейчас: {entry.QueueLength}.",
            EventKind.Started => $"Оператор #{entry.OperatorId} начал звонок по заказу #{entry.OrderId} " +
                $"(попытка {entry.Attempt}). В очереди при изъятии: {entry.QueueLength}.",
            EventKind.Missed => $"Оператор #{entry.OperatorId} не дозвонился по заказу #{entry.OrderId} " +
                $"(попытка {entry.Attempt}).",
            EventKind.Returned => $"Заказ #{entry.OrderId} возвращён в очередь. В очереди сейчас: {entry.QueueLength}.",
            EventKind.Confirmed => $"Оператор #{entry.OperatorId} подтвердил заказ #{entry.OrderId}. Заказ передан на склад.",
            EventKind.Failed => $"Заказ #{entry.OrderId} окончательно провален.",
            EventKind.GenerationFinished => "Генерация заказов завершена.",
            _ => throw new ArgumentOutOfRangeException(nameof(entry), entry.Kind, "Неизвестный тип события.")
        };

        lock (_writeLock)
        {
            WriteEventLine(message);
        }
    }

    public void Finish(Summary summary)
    {
        ArgumentNullException.ThrowIfNull(summary);

        lock (_writeLock)
        {
            WriteRawLine(string.Empty);
            WriteRawLine("Итоговая статистика:");
            WriteRawLine($"  Создано заказов: {summary.Created}");
            WriteRawLine($"  Подтверждено заказов: {summary.Confirmed}");
            WriteRawLine($"  Провалено заказов: {summary.Failed}");
            WriteRawLine($"  Максимальная длина очереди: {summary.MaxQueue}");
            WriteRawLine($"  Суммарное полное время подтверждённых заказов: {FormatDuration(summary.Total)}");
            WriteRawLine($"  Среднее полное время подтверждённого заказа: {FormatDuration(summary.Average)}");
            WriteRawLine($"  Длительность симуляции: {FormatDuration(summary.Elapsed)}");
        }
    }

    public void Dispose()
    {
        lock (_writeLock)
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _file.Dispose();
        }
    }

    private static string FormatJitter(int jitterMs) =>
        jitterMs == 0 ? string.Empty : $" + случайная добавка до {jitterMs} мс";

    private static string FormatDuration(TimeSpan duration) =>
        duration == TimeSpan.Zero ? "0 мс" : $"{duration.TotalMilliseconds:F2} мс";

    private void WriteEventLine(string message) =>
        WriteRawLine($"{DateTimeOffset.Now:HH:mm:ss.fff} - {message}");

    private void WriteRawLine(string line)
    {
        _file.WriteLine(line);
        Console.WriteLine(line);
    }
}