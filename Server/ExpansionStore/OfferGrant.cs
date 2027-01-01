using System.Text.Json;
using System.Text.Json.Serialization;

namespace ExpansionStore.Server;

public class GrantsFile
{
    [JsonPropertyName("version")]
    public int Version { get; set; }

    [JsonPropertyName("offers")]
    public Dictionary<string, OfferGrant> Offers { get; set; } = new Dictionary<string, OfferGrant>();
}

public class OfferGrant
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "";

    [JsonPropertyName("countable")]
    public bool Countable { get; set; }

    [JsonPropertyName("customizations")]
    public List<CustomizationGrant> Customizations { get; set; } = new List<CustomizationGrant>();

    [JsonPropertyName("stashRows")]
    public int StashRows { get; set; }

    [JsonPropertyName("coveredOffers")]
    public List<string> CoveredOffers { get; set; } = new List<string>();

    [JsonPropertyName("items")]
    public List<ItemGrant> Items { get; set; } = new List<ItemGrant>();

    [JsonPropertyName("gift")]
    public string? Gift { get; set; }

    [JsonPropertyName("exchange")]
    public bool Exchange { get; set; }

    [JsonPropertyName("itemTree")]
    public JsonElement? ItemTree { get; set; }

    [JsonPropertyName("requirements")]
    public OfferRequirements? Requirements { get; set; }

    [JsonPropertyName("problem")]
    public string? Problem { get; set; }

    [JsonPropertyName("requiresMod")]
    public string? RequiresMod { get; set; }

    [JsonPropertyName("tokens")]
    public Dictionary<string, int> Tokens { get; set; } = new Dictionary<string, int>();

    [JsonPropertyName("requiresClientMod")]
    public string? RequiresClientMod { get; set; }

    [JsonPropertyName("feature")]
    public bool Feature { get; set; }

    [JsonPropertyName("randomSale")]
    public bool RandomSale { get; set; }

    [JsonPropertyName("foundInRaid")]
    public bool FoundInRaid { get; set; }

    [JsonPropertyName("custom")]
    public List<CustomKindUse> Custom { get; set; } = new List<CustomKindUse>();

    [JsonPropertyName("traderUnlocks")]
    public List<TraderUnlockGrant> TraderUnlocks { get; set; } = new List<TraderUnlockGrant>();
}

public class TraderUnlockGrant
{
    [JsonPropertyName("trader")]
    public string Trader { get; set; } = "";

    [JsonPropertyName("offer")]
    public string Offer { get; set; } = "";

    [JsonPropertyName("item")]
    public string Item { get; set; } = "";

    [JsonPropertyName("hideOnFlea")]
    public bool HideOnFlea { get; set; } = true;
}

public class CustomKindUse
{
    [JsonPropertyName("kind")]
    public string Kind { get; set; } = "";

    [JsonPropertyName("data")]
    public JsonElement? Data { get; set; }
}

public class OfferRequirements
{
    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("maxLevel")]
    public int MaxLevel { get; set; }

    [JsonPropertyName("prestige")]
    public int Prestige { get; set; }

    [JsonPropertyName("traders")]
    public List<TraderRequirement> Traders { get; set; } = new List<TraderRequirement>();

    [JsonPropertyName("ownedOffers")]
    public List<string> OwnedOffers { get; set; } = new List<string>();

    [JsonPropertyName("hideoutArea")]
    public int HideoutArea { get; set; } = -1;

    [JsonPropertyName("hideoutLevel")]
    public int HideoutLevel { get; set; }

    [JsonPropertyName("custom")]
    public List<CustomKindUse> Custom { get; set; } = new List<CustomKindUse>();
}

public class TraderRequirement
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("loyaltyLevel")]
    public int LoyaltyLevel { get; set; }
}

public class ItemGrant
{
    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("count")]
    public int Count { get; set; } = 1;
}

public class CustomizationGrant
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("from")]
    public string From { get; set; } = "";
}
