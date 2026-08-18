using System.Text.Json.Serialization;

namespace SmartMeal.Contracts;

public class OrderItem
{
    [JsonPropertyName("Id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("Quantity")]
    public double Quantity { get; set; }
}