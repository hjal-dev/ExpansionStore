using System.Text.Json.Serialization;

namespace ExpansionStore.Server;

public class PurchaseResponse
{
    [JsonPropertyName("ok")]
    public bool Ok { get; set; }

    [JsonPropertyName("error")]
    public string? Error { get; set; }

    [JsonPropertyName("message")]
    public string? Message { get; set; }

    [JsonPropertyName("repeated")]
    public bool Repeated { get; set; }

    [JsonPropertyName("balance")]
    public long? Balance { get; set; }

    [JsonPropertyName("ownedOffers")]
    public List<string> OwnedOffers { get; set; } = new List<string>();

    [JsonPropertyName("deliveredCustomizations")]
    public int DeliveredCustomizations { get; set; }

    [JsonPropertyName("skippedCustomizations")]
    public int SkippedCustomizations { get; set; }

    [JsonPropertyName("deliveredStashRows")]
    public int DeliveredStashRows { get; set; }

    [JsonPropertyName("deliveredItems")]
    public int DeliveredItems { get; set; }
}
