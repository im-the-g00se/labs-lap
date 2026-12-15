using Core;

namespace Presentation;

internal static class Menu
{
    public static string ReadCommand()
    {
        Console.WriteLine("""

            ── Покупатели ──────────────────
            1 — Список покупателей
            2 — Добавить покупателя
            3 — Изменить покупателя
            4 — Удалить покупателя

            ── Заказы ──────────────────────
            5 — Список заказов
            6 — Добавить заказ с доставкой
            7 — Изменить заказ
            8 — Удалить заказ с доставкой

            ── Доставки ────────────────────
            9 — Список доставок
            10 — Изменить курьера
            11 — Удалить доставку с заказом

            ── Справка ─────────────────────
            12 — Количество заказов покупателя
            13 — Адрес доставки
            14 — Сумма заказов покупателя

            ────────────────────────────────
            0 — Выход

            """);
        return Input.ReadLine("Номер пункта");
    }

    public static async Task ExecuteAsync(string command, IShopFacade shop)
    {
        switch (command)
        {
            case "1":
                PrintList(await shop.GetCustomersAsync(), customer =>
                    $"ID: {customer.Id} | Имя: {customer.Name} | Адрес: {customer.Address} | Возраст: {customer.Age}");
                break;
            case "2":
                int customerId = await shop.AddCustomerAsync(ReadCustomer(0));
                Console.WriteLine($"Покупатель добавлен. ID: {customerId}");
                break;
            case "3":
                await shop.UpdateCustomerAsync(ReadCustomer(Input.ReadId("покупателя")));
                Console.WriteLine("Данные покупателя изменены.");
                break;
            case "4":
                await DeleteAsync("покупателя", "все его заказы и доставки", shop.DeleteCustomerAsync);
                break;
            case "5":
                PrintList(await shop.GetOrdersAsync(), order =>
                    $"ID: {order.Id} | ID покупателя: {order.CustomerId} | Дата: {order.Date:dd.MM.yyyy HH:mm:ss} | Цена: {order.Price:F2}");
                break;
            case "6":
                var newOrder = ReadOrder(0);
                int orderId = await shop.AddOrderAsync(newOrder, Input.ReadText("Сведения о курьере"));
                Console.WriteLine($"Заказ и доставка созданы. ID заказа: {orderId}");
                break;
            case "7":
                await shop.UpdateOrderAsync(ReadOrder(Input.ReadId("заказа")));
                Console.WriteLine("Заказ изменён.");
                break;
            case "8":
                await DeleteAsync("заказа", "связанную доставку", shop.DeleteOrderAsync);
                break;
            case "9":
                PrintList(await shop.GetShipmentsAsync(), shipment =>
                    $"ID: {shipment.Id} | ID заказа: {shipment.OrderId} | Курьер: {shipment.CourierInfo}");
                break;
            case "10":
                await shop.UpdateShipmentAsync(Input.ReadId("доставки"), Input.ReadText("Сведения о курьере"));
                Console.WriteLine("Сведения о курьере изменены.");
                break;
            case "11":
                await DeleteAsync("доставки", "связанный заказ", shop.DeleteShipmentAsync);
                break;
            case "12":
                int count = await shop.GetOrderCountAsync(Input.ReadId("покупателя"));
                Console.WriteLine($"Количество заказов: {count}");
                break;
            case "13":
                string address = await shop.GetShipmentAddressAsync(Input.ReadId("доставки"));
                Console.WriteLine($"Адрес доставки: {address}");
                break;
            case "14":
                double total = await shop.GetTotalPriceAsync(Input.ReadId("покупателя"));
                Console.WriteLine($"Сумма заказов: {total:F2}");
                break;
            default:
                Console.WriteLine("Неизвестный пункт. Выберите номер от 0 до 14.");
                break;
        }
    }

    private static Customer ReadCustomer(int id)
    {
        string name = Input.ReadText("Имя");
        string address = Input.ReadText("Адрес");
        int age = Input.ReadInt("Возраст");
        return new Customer(id, name, address, age);
    }

    private static Order ReadOrder(int id)
    {
        int customerId = Input.ReadId("покупателя");
        DateTime date = Input.ReadDate();
        double price = Input.ReadPrice();
        return new Order(id, customerId, date, price);
    }

    private static void PrintList<T>(List<T> items, Func<T, string> format)
    {
        if (items.Count == 0)
            Console.WriteLine("Список пуст.");

        foreach (var item in items)
            Console.WriteLine(format(item));
    }

    private static async Task DeleteAsync(string entity, string related, Func<int, Task> delete)
    {
        int id = Input.ReadId(entity);
        string answer = Input.ReadLine($"Удалить запись (ID {entity}: {id}) и {related}? Введите «да» для удаления");
        if (!answer.Equals("да", StringComparison.OrdinalIgnoreCase))
        {
            Console.WriteLine("Удаление отменено.");
            return;
        }

        await delete(id);
        Console.WriteLine("Данные удалены.");
    }
}
