# SmartMeal Test Task Solution

## Описание
Решение тестового задания на позицию Middle Fullstack C# Developer.
Реализован консольный клиент для взаимодействия с сервером SmartMeal по протоколам HTTP (Basic Auth) и gRPC.

## Стек технологий
- .NET 8.0
- EF Core 8 + Npgsql (PostgreSQL)
- Serilog (логирование в файл и консоль)
- xUnit + Moq (unit-тесты)
- gRPC / HttpClient

## Структура решения
- **SmartMeal.Contracts** — общие модели, интерфейсы и типы результатов.
- **SmartMeal.Client.Http** — реализация HTTP-клиента с Basic Auth.
- **SmartMeal.Client.Grpc** — реализация gRPC-клиента.
- **SmartMeal.ConsoleApp** — консольное приложение, точка входа, работа с БД.
- **SmartMeal.Tests** — unit-тесты бизнес-логики (валидация ввода, обработка ошибок).

## Запуск приложения
1. Установите PostgreSQL и создайте базу данных.
2. Обновите строку подключения в `appsettings.json`:
   ```json
   "ConnectionStrings": {
     "Default": "Host=localhost;Port=5432;Database=smart_meal_test;Username=postgres;Password=YOUR_PASSWORD"
   }
   ```
3. Для HTTP-режима укажите `BaseUrl`, `Username`, `Password` в секции `ApiSettings`.
4. Для gRPC-режима установите `"UseGrpc": true` и укажите `GrpcAddress`.
5. Запустите:
   ```bash
   dotnet run --project SmartMeal.ConsoleApp
   ```

## Тестирование
Запуск unit-тестов:
```bash
dotnet test SmartMeal.Tests
```
Проверена валидация ввода заказа, обработка ошибок API и маппинг данных.

## Предположения
Все допущения относительно отсутствующих приложений №1–3 описаны в файле [ASSUMPTIONS.md](./ASSUMPTIONS.md).