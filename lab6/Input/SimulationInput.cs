using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using Lab6.Logic;

namespace Lab6.Input;

internal static class SimulationInput
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        AllowTrailingCommas = false,
        ReadCommentHandling = JsonCommentHandling.Disallow,
        PropertyNameCaseInsensitive = false
    };

    public static Settings Load(string path)
    {
        using FileStream file = File.OpenRead(path);
        Settings settings = JsonSerializer.Deserialize<Settings>(file, SerializerOptions)
            ?? throw new JsonException("Ожидается JSON-объект с настройками.");

        settings.Validate();
        return settings;
    }

    public static int? ReadOperatorCount()
    {
        while (true)
        {
            Console.WriteLine("Введи количество операторов (от 1 до 3):");
            string? input = Console.ReadLine();
            if (input is null)
            {
                return null;
            }

            if (int.TryParse(input, NumberStyles.Integer, CultureInfo.InvariantCulture, out int count)
                && count is >= 1 and <= 3)
            {
                return count;
            }

            Console.Error.WriteLine("Нужно ввести целое число от 1 до 3.");
        }
    }
}