using System.Text.Json;
using System.Text.Json.Serialization;
using ExpansionStore.Api;
using Path = System.IO.Path;

namespace ExpansionStore.Server;

public class SnapshotTraderOffer
{
    [JsonPropertyName("trader")]
    public string Trader { get; set; } = "";

    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("price")]
    public string Price { get; set; } = "";
}

public class SnapshotEntry
{
    [JsonPropertyName("id")]
    public string Id { get; set; } = "";

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";
}

public class SnapshotCategory : SnapshotEntry
{
    [JsonPropertyName("parentId")]
    public string? ParentId { get; set; }
}

public class SnapshotItem : SnapshotEntry
{
    [JsonPropertyName("shortName")]
    public string ShortName { get; set; } = "";

    [JsonPropertyName("categoryId")]
    public string CategoryId { get; set; } = "";

    [JsonPropertyName("maxStack")]
    public int MaxStack { get; set; } = 1;

    [JsonPropertyName("price")]
    public double Price { get; set; }

    [JsonPropertyName("modded")]
    public bool Modded { get; set; }

    [JsonPropertyName("questItem")]
    public bool QuestItem { get; set; }
}

public class SnapshotPreset : SnapshotEntry
{
    [JsonPropertyName("tpl")]
    public string Tpl { get; set; } = "";

    [JsonPropertyName("isDefault")]
    public bool IsDefault { get; set; }

    [JsonPropertyName("items")]
    public JsonElement Items { get; set; }
}

public class SnapshotCustomization : SnapshotEntry
{
    [JsonPropertyName("type")]
    public string Type { get; set; } = "";

    [JsonPropertyName("group")]
    public string Group { get; set; } = "";

    [JsonPropertyName("side")]
    public string Side { get; set; } = "";

    [JsonPropertyName("modded")]
    public bool Modded { get; set; }
}

public class SnapshotArea
{
    [JsonPropertyName("id")]
    public int Id { get; set; }

    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("maxLevel")]
    public int MaxLevel { get; set; }
}

public class SnapshotTab : SnapshotEntry
{
    [JsonPropertyName("parentId")]
    public string? ParentId { get; set; }

    [JsonPropertyName("order")]
    public int Order { get; set; }

    [JsonPropertyName("iconUrl")]
    public string IconUrl { get; set; } = "";

    [JsonPropertyName("openForCards")]
    public bool OpenForCards { get; set; }

    [JsonPropertyName("hiddenUntilFilled")]
    public bool HiddenUntilFilled { get; set; }

    [JsonPropertyName("filledBy")]
    public List<string> FilledBy { get; set; } = new List<string>();

    [JsonPropertyName("selectedIconUrl")]
    public string SelectedIconUrl { get; set; } = "";

    [JsonPropertyName("addonId")]
    public string? AddonId { get; set; }
}

public class SnapshotOffer : SnapshotEntry
{
    [JsonPropertyName("price")]
    public int Price { get; set; }

    [JsonPropertyName("purchasable")]
    public bool Purchasable { get; set; }

    [JsonPropertyName("reason")]
    public string? Reason { get; set; }

    [JsonPropertyName("addonId")]
    public string? AddonId { get; set; }
}

public class SnapshotAddon : SnapshotEntry
{
    [JsonPropertyName("fromCode")]
    public bool FromCode { get; set; }

    [JsonPropertyName("author")]
    public string Author { get; set; } = "";

    [JsonPropertyName("version")]
    public string Version { get; set; } = "";

    [JsonPropertyName("folder")]
    public string Folder { get; set; } = "";

    [JsonPropertyName("disabled")]
    public bool Disabled { get; set; }

    [JsonPropertyName("problem")]
    public string? Problem { get; set; }
}

public record SnapshotTokenPack(
    [property: JsonPropertyName("kind")] string Kind,
    [property: JsonPropertyName("name")] string Name,
    [property: JsonPropertyName("count")] int Count,
    [property: JsonPropertyName("icon")] string Icon
);

public class ApiSnapshotFile
{
    [JsonPropertyName("schemaVersion")]
    public int SchemaVersion { get; set; } = 1;

    [JsonPropertyName("storeVersion")]
    public string StoreVersion { get; set; } = "";

    [JsonPropertyName("writtenAt")]
    public string WrittenAt { get; set; } = "";

    [JsonPropertyName("categories")]
    public List<SnapshotCategory> Categories { get; set; } = new List<SnapshotCategory>();

    [JsonPropertyName("tabAliases")]
    public Dictionary<string, string> TabAliases { get; set; } = StoreLayout.OldParentIds();

    [JsonPropertyName("placementAliases")]
    public Dictionary<string, string> PlacementAliases { get; set; } = StorePlacements.Aliases();

    [JsonPropertyName("tokenPacks")]
    public Dictionary<string, SnapshotTokenPack> TokenPacks { get; set; } = TokenOffers.SnapshotPacks();

    [JsonPropertyName("items")]
    public List<SnapshotItem> Items { get; set; } = new List<SnapshotItem>();

    [JsonPropertyName("presets")]
    public List<SnapshotPreset> Presets { get; set; } = new List<SnapshotPreset>();

    [JsonPropertyName("customizations")]
    public List<SnapshotCustomization> Customizations { get; set; } = new List<SnapshotCustomization>();

    [JsonPropertyName("gifts")]
    public List<SnapshotEntry> Gifts { get; set; } = new List<SnapshotEntry>();

    [JsonPropertyName("traders")]
    public List<SnapshotEntry> Traders { get; set; } = new List<SnapshotEntry>();

    [JsonPropertyName("traderOffers")]
    public List<SnapshotTraderOffer> TraderOffers { get; set; } = new List<SnapshotTraderOffer>();

    [JsonPropertyName("quests")]
    public List<SnapshotEntry> Quests { get; set; } = new List<SnapshotEntry>();

    [JsonPropertyName("hideoutAreas")]
    public List<SnapshotArea> HideoutAreas { get; set; } = new List<SnapshotArea>();

    [JsonPropertyName("upgradeKits")]
    public List<HideoutKit> UpgradeKits { get; set; } = new List<HideoutKit>();

    [JsonPropertyName("craftKits")]
    public List<HideoutKit> CraftKits { get; set; } = new List<HideoutKit>();

    [JsonPropertyName("tokens")]
    public List<SnapshotEntry> Tokens { get; set; } = new List<SnapshotEntry>();

    [JsonPropertyName("tabs")]
    public List<SnapshotTab> Tabs { get; set; } = new List<SnapshotTab>();

    [JsonPropertyName("offers")]
    public List<SnapshotOffer> Offers { get; set; } = new List<SnapshotOffer>();

    [JsonPropertyName("addons")]
    public List<SnapshotAddon> Addons { get; set; } = new List<SnapshotAddon>();

    [JsonPropertyName("rewardKinds")]
    public List<RewardKind> RewardKinds { get; set; } = new List<RewardKind>();

    [JsonPropertyName("requirementKinds")]
    public List<RequirementKind> RequirementKinds { get; set; } = new List<RequirementKind>();

    [JsonPropertyName("pictures")]
    public Dictionary<string, string> Pictures { get; set; } = new Dictionary<string, string>();
}
