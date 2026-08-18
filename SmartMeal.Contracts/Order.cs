using System.Text.Json.Serialization;

namespace SmartMeal.Contracts;

public class Order
{
    [JsonPropertyName("OrderId")]
    public string OrderId { get; set; } = Guid.NewGuid().ToString();

    [JsonPropertyName("MenuItems")]
    public List<OrderItem> MenuItems { get; set; } = new();
}