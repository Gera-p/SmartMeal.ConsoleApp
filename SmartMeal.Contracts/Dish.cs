using System.Text.Json.Serialization;

namespace SmartMeal.Contracts;

public class Dish
{
    [JsonPropertyName("Id")]
    public string Id { get; set; } = string.Empty;

    [JsonPropertyName("Article")]
    public string Article { get; set; } = string.Empty;

    [JsonPropertyName("Name")]
    public string Name { get; set; } = string.Empty;

    [JsonPropertyName("Price")]
    public decimal Price { get; set; }

    [JsonPropertyName("IsWeighted")]
    public bool IsWeighted { get; set; }

    [JsonPropertyName("FullPath")]
    public string FullPath { get; set; } = string.Empty;

    [JsonPropertyName("Barcodes")]
    public string[] Barcodes { get; set; } = Array.Empty<string>();
}