using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartMeal.Contracts;

namespace SmartMeal.Client.Http;

internal sealed class GetMenuCommandParameters
{
    [JsonPropertyName("WithPrice")]
    public bool WithPrice { get; set; }
}

internal sealed class GetMenuRequest
{
    [JsonPropertyName("Command")]
    public string Command { get; } = "GetMenu";

    [JsonPropertyName("CommandParameters")]
    public GetMenuCommandParameters CommandParameters { get; } = new() { WithPrice = true };
}

internal sealed class SendOrderRequest
{
    [JsonPropertyName("Command")]
    public string Command { get; } = "SendOrder";

    [JsonPropertyName("CommandParameters")]
    public Order CommandParameters { get; set; } = null!;
}

internal sealed class ServerResponse<T>
{
    [JsonPropertyName("Success")]
    public bool Success { get; set; }

    [JsonPropertyName("ErrorMessage")]
    public string? ErrorMessage { get; set; }

    [JsonPropertyName("Data")]
    public T? Data { get; set; }
}

internal sealed class MenuData
{
    [JsonPropertyName("MenuItems")]
    public Dish[] MenuItems { get; set; } = Array.Empty<Dish>();
}

public sealed class HttpMealService : IMealService
{
    private readonly HttpClient _httpClient;
    private readonly JsonSerializerOptions _jsonOptions;

    public HttpMealService(HttpClient httpClient)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _jsonOptions = new JsonSerializerOptions
        {
            PropertyNamingPolicy = null,
            PropertyNameCaseInsensitive = true,
            DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
        };
    }

    public async Task<Result<Dish[]>> GetDishesAsync(CancellationToken ct = default)
    {
        try
        {
            using var httpResponse = await _httpClient.PostAsJsonAsync(string.Empty, new GetMenuRequest(), _jsonOptions, ct).ConfigureAwait(false);
            var serverResponse = await httpResponse.Content.ReadFromJsonAsync<ServerResponse<MenuData>>(_jsonOptions, ct).ConfigureAwait(false);

            if (serverResponse is null)
                return Result<Dish[]>.Fail("Server returned empty response");

            if (!serverResponse.Success)
                return Result<Dish[]>.Fail(serverResponse.ErrorMessage ?? "Unknown server error");

            var menuItems = serverResponse.Data?.MenuItems ?? Array.Empty<Dish>();
            return Result<Dish[]>.Ok(menuItems);
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            return Result<Dish[]>.Fail($"JSON deserialization failed: {ex.Message}");
        }
        catch (HttpRequestException ex)
        {
            return Result<Dish[]>.Fail($"HTTP request failed: {ex.Message}");
        }
    }

    public async Task<Result<string>> SubmitOrderAsync(Order order, CancellationToken ct = default)
    {
        try
        {
            var request = new SendOrderRequest { CommandParameters = order };
            using var httpResponse = await _httpClient.PostAsJsonAsync(string.Empty, request, _jsonOptions, ct).ConfigureAwait(false);
            var serverResponse = await httpResponse.Content.ReadFromJsonAsync<ServerResponse<object>>(_jsonOptions, ct).ConfigureAwait(false);

            if (serverResponse is null)
                return Result<string>.Fail("Server returned empty response");

            if (!serverResponse.Success)
                return Result<string>.Fail(serverResponse.ErrorMessage ?? "Unknown server error");

            return Result<string>.Ok("OK");
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (JsonException ex)
        {
            return Result<string>.Fail($"JSON deserialization failed: {ex.Message}");
        }
        catch (HttpRequestException ex)
        {
            return Result<string>.Fail($"HTTP request failed: {ex.Message}");
        }
    }
}