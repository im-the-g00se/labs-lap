using System.Data.Common;
using Core;
using DatabaseContext;
using Microsoft.EntityFrameworkCore;
using Presentation;

try
{
    using var db = new ShopDbContext();
    db.Database.Migrate();
}
catch (Exception error) when (error is DbException or TimeoutException or InvalidOperationException
                              or ArgumentException or FormatException or OverflowException)
{
    Console.Error.WriteLine("Не удалось подготовить базу данных. Проверьте, запущен ли PostgreSQL и есть ли у пользователя lab7 доступ к базе lab7.");
    return 1;
}

while (true)
{
    try
    {
        string command = Menu.ReadCommand();
        if (command == "0")
            break;

        using var db = new ShopDbContext();
        Menu.Execute(command, new ShopFacade(db));
    }
    catch (EndOfStreamException)
    {
        break;
    }
    catch (ShopException error)
    {
        Console.WriteLine(error.Message);
    }
    catch (DbUpdateException)
    {
        Console.WriteLine("Не удалось сохранить изменения. Проверьте, что связанные записи существуют.");
    }
    catch (Exception error) when (error is DbException or TimeoutException)
    {
        Console.WriteLine("Ошибка при обращении к PostgreSQL. Проверьте подключение к базе данных.");
    }

    if (!Console.IsInputRedirected)
    {
        Console.WriteLine();
        Console.WriteLine("Нажмите любую клавишу для возврата в меню или Esc для выхода.");
        if (Console.ReadKey(intercept: true).Key == ConsoleKey.Escape)
            break;
    }
}

return 0;
