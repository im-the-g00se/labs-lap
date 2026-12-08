using System.Diagnostics;
using System.Text.Json;
using Lab6.Input;
using Lab6.Logic;
using Lab6.Output;

namespace Lab6;

internal static class SimulationApplication
{
    public static async Task<int> RunAsync()
    {
        if (!SimulationInput.TryReadWorkerCount(out int workerCount))
        {
            Console.Error.WriteLine("Ввод завершён. Количество сотрудников склада не указано.");
            return 1;
        }

        string settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
        SimulationSettings settings;
        try
        {
            settings = SimulationInput.LoadSettings(settingsPath);
        }
        catch (FileNotFoundException)
        {
            Console.Error.WriteLine($"Файл настроек не найден: {settingsPath}");
            return 1;
        }
        catch (Exception exception)
            when (exception is IOException or UnauthorizedAccessException or JsonException or InvalidDataException)
        {
            Console.Error.WriteLine($"Ошибка в файле настроек '{settingsPath}': {exception.Message}");
            return 1;
        }

        string logPath = Path.Combine(FindProjectDirectory() ?? Environment.CurrentDirectory, "simulation.log");
        try
        {
            using var log = new SimulationLog(logPath);
            await RunSimulationAsync(workerCount, settings, log);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            Console.Error.WriteLine($"Ошибка записи журнала '{logPath}': {exception.Message}");
            return 1;
        }

        return 0;
    }

    private static string? FindProjectDirectory()
    {
        for (DirectoryInfo? directory = new(AppContext.BaseDirectory); directory is not null; directory = directory.Parent)
        {
            if (File.Exists(Path.Combine(directory.FullName, "lab6.csproj")))
            {
                return directory.FullName;
            }
        }

        return null;
    }

    private static async Task RunSimulationAsync(int workerCount, SimulationSettings settings, SimulationLog log)
    {
        var generator = new OrderGenerator();
        var manager = new OrderManager();

        generator.OrderCreated += log.ReportOrderCreated;
        generator.OrderCreated += manager.HandleOrderCreated;
        manager.OrderQueued += log.ReportOrderQueued;
        manager.OrderTaken += log.ReportOrderStarted;
        manager.OrderCancelled += log.ReportOrderCancelled;

        var workerTasks = new Task[workerCount];
        for (int index = 0; index < workerTasks.Length; index++)
        {
            var worker = new WarehouseWorker(index + 1);
            worker.OrderCompleted += log.ReportOrderCompleted;
            worker.OrderDelayed += log.ReportOrderDelayed;
            worker.OrderDamaged += log.ReportOrderDamaged;
            workerTasks[index] = worker.ProcessOrdersAsync(manager, settings);
        }

        long startedAt = Stopwatch.GetTimestamp();
        try
        {
            await generator.GenerateAsync(
                settings.OrderCount,
                settings.GenerationIntervalMilliseconds,
                settings.MaxGenerationRandomDelayMilliseconds);
        }
        finally
        {
            manager.CompleteGeneration();
            await Task.WhenAll(workerTasks);
        }

        TimeSpan simulationDuration = Stopwatch.GetElapsedTime(startedAt);
        log.ReportStatistics(manager.GetStatistics(), simulationDuration);
    }
}
