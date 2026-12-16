using System.Globalization;

namespace Presentation;

internal static class Input
{
    private static readonly string[] DateFormats =
    [
        "dd.MM.yyyy", "dd.MM.yyyy HH:mm", "dd.MM.yyyy HH:mm:ss",
        "yyyy-MM-dd", "yyyy-MM-dd HH:mm", "yyyy-MM-dd HH:mm:ss"
    ];

    public static string ReadLine(string prompt)
    {
        Console.Write($"{prompt}: ");
        return Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
    }

    public static string ReadText(string prompt)
    {
        while (true)
        {
            string text = ReadLine(prompt);
            if (text.Length == 0)
                Console.WriteLine("Поле не может быть пустым.");
            else if (text.Any(char.IsControl))
                Console.WriteLine("Введите текст без управляющих символов.");
            else
                return text;
        }
    }

    public static int ReadInt(string prompt)
    {
        while (true)
        {
            if (int.TryParse(ReadLine(prompt), out int number))
                return number;

            Console.WriteLine("Введите целое число.");
        }
    }

    public static int ReadId(string entity)
    {
        while (true)
        {
            int id = ReadInt($"ID {entity}");
            if (id > 0)
                return id;

            Console.WriteLine("ID должен быть положительным.");
        }
    }

    public static DateTime ReadDate()
    {
        while (true)
        {
            string text = ReadLine("Дата заказа (ДД.ММ.ГГГГ, можно добавить ЧЧ:ММ)");
            if (DateTime.TryParseExact(text, DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
                return date;

            Console.WriteLine("Некорректная дата. Пример: 25.12.2026 14:30.");
        }
    }

    public static double ReadPrice()
    {
        const NumberStyles style = NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint;
        while (true)
        {
            string text = ReadLine("Цена").Replace(',', '.');
            if (double.TryParse(text, style, CultureInfo.InvariantCulture, out double price) && double.IsFinite(price))
                return price;

            Console.WriteLine("Введите число, например 125,50 или 125.50.");
        }
    }
}
