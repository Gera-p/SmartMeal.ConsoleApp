using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Moq;
using SmartMeal.ConsoleApp;
using SmartMeal.Contracts;
using Xunit;

namespace SmartMeal.Tests;

public class AppRunnerTests
{
    private readonly Mock<IMealService> _mealServiceMock;
    private readonly Mock<ILogger<AppRunner>> _loggerMock;
    private readonly IServiceProvider _serviceProvider;

    public AppRunnerTests()
    {
        _mealServiceMock = new Mock<IMealService>();
        _loggerMock = new Mock<ILogger<AppRunner>>();

        // Настраиваем изолированный DI-контейнер для тестов
        var services = new ServiceCollection();

        // Регистрируем InMemory БД для изоляции от PostgreSQL
        services.AddDbContext<SmartMealContext>(options =>
            options.UseInMemoryDatabase("TestDb_" + Guid.NewGuid()));

        // Регистрируем моки сервисов
        services.AddSingleton(_ => _mealServiceMock.Object);
        services.AddSingleton(_ => _loggerMock.Object);

        // Важно: регистрируем сам IServiceProvider, чтобы он был доступен внутри AppRunner
        services.AddSingleton<IServiceProvider>(sp => sp);

        _serviceProvider = services.BuildServiceProvider();
    }

    [Fact]
    public async Task RunAsync_WhenServerReturnsError_StopsExecution()
    {
        // Arrange
        _mealServiceMock.Setup(s => s.GetDishesAsync(It.IsAny<CancellationToken>()))
            .ReturnsAsync(Result<Dish[]>.Fail("Test error"));

        var runner = new AppRunner(_serviceProvider, _mealServiceMock.Object, _loggerMock.Object);

        // Act
        await runner.RunAsync();

        // Assert: Проверяем, что метод отправки заказа НИКОГДА не вызывался
        _mealServiceMock.Verify(s => s.SubmitOrderAsync(It.IsAny<Order>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Theory]
    [InlineData("A1004292:1;A1004293:0.5", true)]      // Валидный ввод
    [InlineData("INVALID:1", false)]                   // Несуществующий код
    [InlineData("A1004292:-1", false)]                 // Отрицательное количество
    [InlineData("A1004292:abc", false)]                // Не число
    [InlineData("", false)]                            // Пустая строка
    [InlineData("A1004292:0", false)]                  // Нулевое количество
    public void TryParseOrderInput_ValidatesCorrectly(string input, bool expectedResult)
    {
        // Arrange
        var validCodes = new HashSet<string> { "A1004292", "A1004293" };
        var items = new Dictionary<string, double>();

        // Создаем пустой ServiceProvider (для парсинга он не нужен, но конструктор требует)
        var emptyServiceProvider = new ServiceCollection().BuildServiceProvider();

        // Создаем МОК логгера (ОБЯЗАТЕЛЬНО, иначе будет NullReferenceException)
        var loggerMock = new Mock<ILogger<AppRunner>>();

        // Создаем экземпляр AppRunner с минимальными зависимостями
        var runner = new AppRunner(emptyServiceProvider, _mealServiceMock.Object, loggerMock.Object);

        // Act
        var result = runner.TryParseOrderInput(input, items, validCodes);

        // Assert
        Assert.Equal(expectedResult, result);
    }
}