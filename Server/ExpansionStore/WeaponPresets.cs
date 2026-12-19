using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server;

public class WeaponPresetFile
{
    [JsonPropertyName("name")]
    public string Name { get; set; } = "";

    [JsonPropertyName("author")]
    public string Author { get; set; } = "";

    [JsonPropertyName("price")]
    public int Price { get; set; }

    [JsonPropertyName("level")]
    public int Level { get; set; }

    [JsonPropertyName("description")]
    public string Description { get; set; } = "";

    [JsonPropertyName("items")]
    public JsonElement? Items { get; set; }
}

[Injectable(InjectionType.Singleton)]
public class WeaponPresets(ModSettings settings, ISptLogger<WeaponPresets> logger)
{
    private const string TabId = "fe3cf122fd262884d7672597";
    private const string PageId = "30e95b2f714983f874b70017";

    private const string TabIcon = "/files/shop/6a26d1cef2c0bf1fe5056af8.png";
    private const string TabIconSelected = "/files/shop/6a392b1b4987f9e04202bc6d.png";

    public string WeaponsFolder
    {
        get { return Path.Combine(settings.ModFolder, "store", "weapons"); }
    }

    public List<string> FindFolders()
    {
        List<string> folders = new List<string>();
        if (!Directory.Exists(WeaponsFolder))
        {
            return folders;
        }

        foreach (string folder in Directory.GetDirectories(WeaponsFolder))
        {
            if (File.Exists(Path.Combine(folder, "preset.json")))
            {
                folders.Add(folder);
            }
        }

        folders.Sort(string.CompareOrdinal);
        return folders;
    }

    public static string OfferIdFor(string folderName)
    {
        byte[] hash = MD5.HashData(Encoding.UTF8.GetBytes("expansionstore-weapon-" + folderName));
        return Convert.ToHexString(hash).ToLowerInvariant().Substring(0, 24);
    }

    public List<KeyValuePair<string, string>> FindImages()
    {
        List<KeyValuePair<string, string>> images = new List<KeyValuePair<string, string>>();
        foreach (string folder in FindFolders())
        {
            string offerId = OfferIdFor(Path.GetFileName(folder));
            string card = Path.Combine(folder, "card.png");
            string wide = Path.Combine(folder, "wide.png");
            if (File.Exists(card))
            {
                images.Add(new KeyValuePair<string, string>(offerId + "card", card));
            }
            if (File.Exists(wide))
            {
                images.Add(new KeyValuePair<string, string>(offerId + "wide", wide));
            }
        }

        return images;
    }

    public ExtensionContent? BuildExtension()
    {
        List<string> folders = FindFolders();
        if (folders.Count == 0)
        {
            return null;
        }

        ExtensionContent content = new ExtensionContent();
        content.Name = "weapons";
        content.Folder = WeaponsFolder;
        Dictionary<string, string> text = new Dictionary<string, string>();
        content.Locale["en"] = text;

        List<object> blocks = new List<object>();
        int position = 0;

        foreach (string folder in folders)
        {
            string folderName = Path.GetFileName(folder);
            WeaponPresetFile? preset;
            try
            {
                preset = JsonSerializer.Deserialize<WeaponPresetFile>(File.ReadAllText(Path.Combine(folder, "preset.json")));
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] weapon preset '" + folderName + "' skipped, preset.json unreadable: " + error.Message);
                continue;
            }

            if (preset == null || !preset.Items.HasValue || preset.Items.Value.ValueKind != JsonValueKind.Array)
            {
                logger.Warning("[ExpansionStore] weapon preset '" + folderName + "' skipped: no weapon in it (\"items\")");
                continue;
            }

            if (preset.Price < 1)
            {
                logger.Warning("[ExpansionStore] weapon preset '" + folderName + "' skipped: set a price of 1 TC or more");
                continue;
            }

            string id = OfferIdFor(folderName);
            string name = preset.Name.Length > 0 ? preset.Name : folderName;
            string card = File.Exists(Path.Combine(folder, "card.png")) ? "/files/shop/" + id + "card.webp" : "";
            string wide = File.Exists(Path.Combine(folder, "wide.png")) ? "/files/shop/" + id + "wide.webp" : card;
            int pieces = preset.Items.Value.GetArrayLength();

            blocks.Add(
                new Dictionary<string, object>
                {
                    { "offerId", id },
                    { "nameKey", "offer." + id + ".name" },
                    { "subtitleKey", "offer." + id + ".subtitle" },
                    { "additionalSubtitleKey", "offer." + id + ".additionalSubtitle" },
                    { "additionalSubtitleLabelKey", "offer." + id + ".additionalSubtitleLabel" },
                    { "purchasePopupImage", wide },
                    {
                        "images",
                        new List<string> { card }
                    },
                    {
                        "position",
                        new Dictionary<string, int> { { "x", position % 4 }, { "y", position / 4 } }
                    },
                    { "aspectRatio", "1:1" },
                    { "purchaseMethod", "INTERNAL_CURRENCY" },
                    { "itemsCount", 1 },
                    { "countable", true },
                    { "tags", new List<string>() },
                    {
                        "scope",
                        new List<string> { "EFT" }
                    },
                    { "type", "OFFER" },
                }
            );
            position++;

            content.Offers.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "id", id },
                        { "nameKey", "offer." + id + ".name" },
                        { "descriptionKey", "offer." + id + ".description" },
                        { "subtitleKey", "offer." + id + ".subtitle" },
                        { "purchaseMethod", "INTERNAL_CURRENCY" },
                        { "countable", true },
                        {
                            "detailImages",
                            new List<object>
                            {
                                new Dictionary<string, string> { { "url", wide }, { "thumbUrl", card } },
                            }
                        },
                        { "items", new List<object>() },
                        { "tags", new List<string>() },
                        { "relatedOffers", new List<string>() },
                        { "showBundleComposition", false },
                    }
                )
            );

            content.Prices.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "id", id },
                        { "amount", preset.Price },
                        { "amountWithDiscount", preset.Price },
                        { "multiplier", 1 },
                        { "status", "AVAILABLE" },
                    }
                )
            );

            string author = preset.Author.Length > 0 ? "by " + preset.Author : "Weapon preset";
            text["offer." + id + ".name"] = name;
            text["offer." + id + ".subtitle"] = author;
            text["offer." + id + ".description"] =
                (preset.Description.Length > 0 ? preset.Description + " " : "")
                + "A complete weapon ("
                + pieces
                + " parts). Arrives in your messages and stays there for a year. Can be bought again.";
            text["offer." + id + ".additionalSubtitle"] = "";
            text["offer." + id + ".additionalSubtitleLabel"] = "";

            OfferGrant grant = new OfferGrant();
            grant.Name = name;
            grant.Kind = "weapon";
            grant.Countable = true;
            grant.ItemTree = preset.Items.Value.Clone();
            if (preset.Level > 0)
            {
                grant.Requirements = new OfferRequirements();
                grant.Requirements.Level = preset.Level;
            }
            content.Grants[id] = grant;
        }

        if (content.Offers.Count == 0)
        {
            return null;
        }

        content.Menu.Add(
            JsonSerializer.SerializeToElement(
                new Dictionary<string, object?>
                {
                    { "id", TabId },
                    { "pageId", PageId },
                    { "parentId", null },
                    { "nameKey", "menu." + TabId + ".name" },
                    { "order", 13 },
                    { "iconUrl", TabIcon },
                    { "selectedIconUrl", TabIconSelected },
                    { "soundTheme", null },
                    { "labels", new List<string>() },
                }
            )
        );
        text["menu." + TabId + ".name"] = "Weapons";

        content.Pages.Add(JsonSerializer.SerializeToElement(new Dictionary<string, object> { { "id", PageId }, { "blocks", blocks } }));

        return content;
    }
}
