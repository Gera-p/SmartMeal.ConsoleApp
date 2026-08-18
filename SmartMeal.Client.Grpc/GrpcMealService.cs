using Google.Protobuf.WellKnownTypes;
using SmartMeal.Client.Grpc.Protos;
using SmartMeal.Contracts;

namespace SmartMeal.Client.Grpc;

public class GrpcMealService : IMealService
{
    private readonly SmsTestService.SmsTestServiceClient _client;

    public GrpcMealService(SmsTestService.SmsTestServiceClient client) => _client = client;

    public async Task<Result<Dish[]>> GetDishesAsync(CancellationToken ct = default)
    {
        try
        {
            var response = await _client.GetMenuAsync(new BoolValue { Value = true }, cancellationToken: ct);

            if (!response.Success)
                return Result<Dish[]>.Fail(response.ErrorMessage);

            var dishes = response.MenuItems.Select(d => new Dish
            {
                Id = d.Id,
                Article = d.Article,
                Name = d.Name,
                Price = (decimal)d.Price,
                IsWeighted = d.IsWeighted,
                FullPath = d.FullPath,
                Barcodes = d.Barcodes.ToArray()
            }).ToArray();

            return Result<Dish[]>.Ok(dishes);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Result<Dish[]>.Fail($"gRPC call failed: {ex.Message}");
        }
    }

    public async Task<Result<string>> SubmitOrderAsync(SmartMeal.Contracts.Order order, CancellationToken ct = default)
    {
        try
        {
            var grpcOrder = new SmartMeal.Client.Grpc.Protos.Order
            {
                Id = order.OrderId
            };
            grpcOrder.OrderItems.AddRange(order.MenuItems.Select(i => new SmartMeal.Client.Grpc.Protos.OrderItem
            {
                Id = i.Id,
                Quantity = i.Quantity
            }));

            var response = await _client.SendOrderAsync(grpcOrder, cancellationToken: ct);

            if (!response.Success)
                return Result<string>.Fail(response.ErrorMessage);

            return Result<string>.Ok("OK");
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            return Result<string>.Fail($"gRPC call failed: {ex.Message}");
        }
    }

}