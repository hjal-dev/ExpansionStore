using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExpansionStore.Server;

public class OfferAvailability
{
    [JsonPropertyName("purchasable")]
    public bool Purchasable { get; set; }

    [JsonPropertyName("price")]
    public int Price { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }
}

public class CatalogResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; } = true;

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("language")]
    public string Language { get; set; } = "en";

    [JsonPropertyName("menu")]
    public List<JsonElement> Menu { get; set; } = new List<JsonElement>();

    [JsonPropertyName("pages")]
    public List<JsonElement> Pages { get; set; } = new List<JsonElement>();

    [JsonPropertyName("offers")]
    public List<JsonElement> Offers { get; set; } = new List<JsonElement>();

    [JsonPropertyName("prices")]
    public List<JsonElement> Prices { get; set; } = new List<JsonElement>();

    [JsonPropertyName("locale")]
    public Dictionary<string, string> Locale { get; set; } = new Dictionary<string, string>();

    [JsonPropertyName("availability")]
    public Dictionary<string, OfferAvailability> Availability { get; set; } = new Dictionary<string, OfferAvailability>();

    [JsonPropertyName("missingImages")]
    public List<string> MissingImages { get; set; } = new List<string>();
}
