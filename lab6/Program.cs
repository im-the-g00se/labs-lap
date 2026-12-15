using System.Text.Json;
using Lab6.Input;
using Lab6.Logic;
using Lab6.Output;

if (args.Length != 0)
{
    Console.Error.WriteLine("Ошибка: параметры командной строки не поддерживаются; число операторов вводится при запуске.");
    return 1;
}

string settingsPath = Path.Combine(AppContext.BaseDirectory, "appsettings.json");
Settings settings;
try
{
    settings = SimulationInput.Load(settingsPath);
}
catch (FileNotFoundException)
{
    Console.Error.WriteLine($"Ошибка: файл настроек не найден: {settingsPath}");
    return 1;
}
catch (JsonException error)
{
    Console.Error.WriteLine($"Ошибка в файле настроек '{settingsPath}' (строка {error.LineNumber + 1}): {error.Message}");
    return 1;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException)
{
    Console.Error.WriteLine($"Ошибка в файле настроек '{settingsPath}': {error.Message}");
    return 1;
}

int? operators = SimulationInput.ReadOperatorCount();
if (operators is null)
{
    Console.Error.WriteLine("Ввод завершён: число операторов не задано.");
    return 1;
}

string logDirectory = Path.Combine(Environment.CurrentDirectory, "logs");
string logPath = Path.Combine(logDirectory, $"simulation-{DateTime.Now:yyyyMMdd-HHmmss-fffffff}-{operators}.log");
try
{
    Directory.CreateDirectory(logDirectory);
    using var log = new SimulationLog(logPath);
    var simulation = new Simulation(settings);
    simulation.Changed += log.Write;
    log.Header(settings, operators.Value);
    log.Finish(await simulation.RunAsync(operators.Value));
    Console.WriteLine($"Журнал сохранён: {logPath}");
    return 0;
}
catch (Exception error) when (error is IOException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Ошибка записи журнала '{logPath}': {error.Message}");
    return 1;
}
