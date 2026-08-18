using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using SmartMeal.Contracts;

namespace SmartMeal.ConsoleApp;

public class AppRunner
{
    private readonly IServiceProvider _serviceProvider;
    private readonly IMealService _mealService;
    private readonly ILogger<AppRunner> _logger;

    public AppRunner(
        IServiceProvider serviceProvider,
        IMealService mealService,
        ILogger<AppRunner> logger)
    {
        _serviceProvider = serviceProvider;
        _mealService = mealService;
        _logger = logger;
    }

    public async Task RunAsync(CancellationToken ct = default)
    {
        // 1. Инициализация БД
        using var scope = _serviceProvider.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<SmartMealContext>();

        _logger.LogInformation("Initializing database...");
        await db.Database.EnsureCreatedAsync(ct);
        _logger.LogInformation("Database initialized successfully.");

        // 2. Получение блюд
        var dishesResult = await _mealService.GetDishesAsync(ct);
        if (!dishesResult.IsSuccess)
        {
            _logger.LogError("Failed to get dishes: {Error}", dishesResult.ErrorMessage);
            Console.WriteLine($"Ошибка: {dishesResult.ErrorMessage}");
            return;
        }

        var dishes = dishesResult.Value;

        // 3. Запись в БД и вывод в консоль
        await db.Dishes.AddRangeAsync(dishes.Select(MapToEntity), ct);
        await db.SaveChangesAsync(ct);

        foreach (var dish in dishes)
            Console.WriteLine($"{dish.Name} – {dish.Article} – {dish.Price:F2}");

        // 4. Создание заказа
        var order = new Order();

        // Маппинг Article → Id для формирования заказа
        var articleToId = dishes.ToDictionary(
            d => d.Article,
            d => d.Id,
            StringComparer.OrdinalIgnoreCase);

        var validCodes = articleToId.Keys.ToHashSet(StringComparer.OrdinalIgnoreCase);
        var orderItems = new Dictionary<string, double>();

        // 5-6. Ввод и валидация позиций
        do
        {
            Console.Write("\nВведите позиции заказа (Код1:Кол-во1;Код2:Кол-во2): ");
            var userInput = Console.ReadLine()?.Trim() ?? string.Empty;

            if (TryParseOrderInput(userInput, orderItems, validCodes))
                break;

            Console.WriteLine("Попробуйте снова.\n");
        } while (true);

        // 7. Формирование и отправка заказа
        foreach (var item in orderItems)
        {
            order.MenuItems.Add(new OrderItem
            {
                Id = articleToId[item.Key],
                Quantity = item.Value
            });
        }

        var submitResult = await _mealService.SubmitOrderAsync(order, ct);

        // 8. Вывод результата
        if (submitResult.IsSuccess)
            Console.WriteLine("УСПЕХ");
        else
            Console.WriteLine(submitResult.ErrorMessage);
    }

    internal bool TryParseOrderInput(string input, Dictionary<string, double> items, HashSet<string> validCodes)
    {
        items.Clear();

        // Безопасная проверка на null/пустоту
        if (string.IsNullOrWhiteSpace(input))
        {
            _logger?.LogWarning("❌ Ввод пуст. Используйте формат: Код1:Количество1;Код2:Количество2");
            return false;
        }

        var parts = input.Split(';', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

        if (parts.Length == 0)
        {
            _logger?.LogWarning("❌ Ввод пуст после очистки.");
            return false;
        }

        foreach (var part in parts)
        {
            var kv = part.Split(':');
            if (kv.Length != 2)
            {
                _logger?.LogWarning("❌ Неверный формат сегмента '{Part}'. Ожидается 'Код:Количество'.", part);
                return false;
            }

            var code = kv[0].Trim();
            var qtyRaw = kv[1].Trim();

            if (!validCodes.Contains(code))
            {
                _logger?.LogWarning("❌ Код '{Code}' не найден в базе блюд.", code);
                return false;
            }

            // Используем инвариантную культуру для надежного парсинга double
            if (!double.TryParse(qtyRaw, System.Globalization.NumberStyles.Any,
                                 System.Globalization.CultureInfo.InvariantCulture, out var qty) || qty <= 0)
            {
                _logger?.LogWarning("❌ Некорректное количество '{Qty}' для кода {Code}. Должно быть > 0.", qtyRaw, code);
                return false;
            }

            items[code] = qty;
        }

        return true;
    }

    private static DishEntity MapToEntity(Dish d) => new()
    {
        Article = d.Article,
        Id = d.Id,
        Name = d.Name,
        Price = d.Price,
        IsWeighted = d.IsWeighted,
        FullPath = d.FullPath
    };
}