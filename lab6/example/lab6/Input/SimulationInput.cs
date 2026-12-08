using System.Text.Json;
using Lab6.Logic;

namespace Lab6.Input;

internal static class SimulationInput
{
    public static bool TryReadWorkerCount(out int workerCount)
    {
        while (true)
        {
            Console.WriteLine("Введи количество сотрудников склада (от 1 до 3):");
            string? input = Console.ReadLine();
            if (input is null)
            {
                workerCount = 0;
                return false;
            }

            if (int.TryParse(input, out workerCount) && workerCount is >= 1 and <= 3)
            {
                return true;
            }

            Console.Error.WriteLine("Нужно ввести целое число от 1 до 3.");
        }
    }

    public static SimulationSettings LoadSettings(string path)
    {
        using FileStream file = File.OpenRead(path);
        SimulationSettings settings = JsonSerializer.Deserialize<SimulationSettings>(file)
            ?? throw new JsonException("Ожидается JSON-объект с настройками.");

        settings.Validate();
        return settings;
    }
}
