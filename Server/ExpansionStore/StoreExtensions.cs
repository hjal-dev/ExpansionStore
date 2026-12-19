using System.Text.Json;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;

namespace ExpansionStore.Server;

public class ExtensionContent
{
    public string Name { get; set; } = "";

    public string Folder { get; set; } = "";

    public AddonInfo? Addon { get; set; }

    public List<JsonElement> Menu { get; set; } = new List<JsonElement>();

    public List<JsonElement> Pages { get; set; } = new List<JsonElement>();

    public List<JsonElement> Offers { get; set; } = new List<JsonElement>();

    public List<JsonElement> Placements { get; set; } = new List<JsonElement>();

    public List<JsonElement> Prices { get; set; } = new List<JsonElement>();

    public Dictionary<string, Dictionary<string, string>> Locale { get; set; } = new Dictionary<string, Dictionary<string, string>>();

    public Dictionary<string, OfferGrant> Grants { get; set; } = new Dictionary<string, OfferGrant>();
}

[Injectable(InjectionType.Singleton)]
public class StoreExtensions(
    ModSettings settings,
    WeaponPresets weaponPresets,
    TokenOffers tokenOffers,
    StoreAddons addons,
    CodeAddons codeAddons,
    ISptLogger<StoreExtensions> logger
)
{
    private const int FirstAddonOrder = 100;

    public string ExtensionsFolder
    {
        get { return Path.Combine(settings.ModFolder, "store", "extensions"); }
    }

    public List<string> FindFolders()
    {
        List<string> folders = FindBuiltInFolders();
        foreach (AddonInfo addon in addons.GetAll())
        {
            if (addon.Problem == null && !addon.Disabled && !addon.FromCode)
            {
                folders.Add(addon.Folder);
            }
        }

        return folders;
    }

    public List<AddonInfo> FindCodeAddons()
    {
        List<AddonInfo> found = new List<AddonInfo>();
        foreach (AddonInfo addon in addons.GetAll())
        {
            if (addon.Problem == null && !addon.Disabled && addon.FromCode)
            {
                found.Add(addon);
            }
        }

        return found;
    }

    public string DescribeAddons()
    {
        List<string> names = new List<string>();
        foreach (AddonInfo addon in addons.GetAll())
        {
            if (addon.Problem == null && !addon.Disabled)
            {
                names.Add(addon.Name + " " + addon.Version);
            }
        }

        return names.Count == 0 ? "none" : string.Join(", ", names);
    }

    public bool HasOwnPrice(string offerId)
    {
        return addons.Overrides.Prices!.TryGetValue(offerId, out int amount) && amount > 0;
    }

    public string NameFor(string folder)
    {
        AddonInfo? addon = addons.FindByFolder(folder);
        return addon != null ? addon.Name : Path.GetFileName(folder);
    }

    private List<string> FindBuiltInFolders()
    {
        List<string> folders = new List<string>();
        if (!Directory.Exists(ExtensionsFolder))
        {
            return folders;
        }

        foreach (string folder in Directory.GetDirectories(ExtensionsFolder))
        {
            if (File.Exists(Path.Combine(folder, StoreAddons.InfoFileName)))
            {
                continue;
            }

            string name = Path.GetFileName(folder);
            if (name.StartsWith("_") && !settings.Config.LoadExampleExtension)
            {
                continue;
            }

            folders.Add(folder);
        }

        folders.Sort(string.CompareOrdinal);
        return folders;
    }

    public List<ExtensionContent> LoadAll()
    {
        List<ExtensionContent> loaded = new List<ExtensionContent>();

        foreach (string folder in FindFolders())
        {
            try
            {
                loaded.Add(LoadOne(folder));
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] extension '" + NameFor(folder) + "' skipped, couldn't read it: " + error.Message);
                AddonInfo? broken = addons.FindByFolder(folder);
                if (broken != null)
                {
                    broken.Problem = "its files can't be read: " + error.Message;
                }
            }
        }

        foreach (AddonInfo addon in FindCodeAddons())
        {
            try
            {
                ExtensionContent content = codeAddons.Build(addon);
                FillGaps(content);
                ApplyPriceOverrides(content);
                loaded.Add(content);
            }
            catch (Exception error)
            {
                addon.Problem = "its cards couldn't be built: " + error.Message;
                logger.Error("[ExpansionStore] add-on '" + addon.Name + "' skipped, its cards couldn't be built: " + error);
            }
        }

        try
        {
            ExtensionContent? weapons = weaponPresets.BuildExtension();
            if (weapons != null)
            {
                loaded.Add(weapons);
            }
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] weapon presets skipped, couldn't read them: " + error.Message);
        }

        loaded.Add(tokenOffers.BuildExtension());

        ExtensionContent? emptyTabs = StoreOptionalTabs.BuildMissing(loaded);
        if (emptyTabs != null)
        {
            loaded.Insert(0, emptyTabs);
        }

        return loaded;
    }

    private ExtensionContent LoadOne(string folder)
    {
        ExtensionContent content = new ExtensionContent();
        content.Name = NameFor(folder);
        content.Addon = addons.FindByFolder(folder);
        content.Folder = folder;

        string contentPath = Path.Combine(folder, "content.json");
        using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(contentPath)))
        {
            JsonElement root = document.RootElement;

            ReadList(root, "menu", content.Menu);
            ReadList(root, "pages", content.Pages);
            ReadList(root, "offers", content.Offers);
            if (content.Addon != null)
            {
                ReadList(root, "placements", content.Placements);
            }
            ReadList(root, "prices", content.Prices);

            if (root.TryGetProperty("locale", out JsonElement locale) && locale.ValueKind == JsonValueKind.Object)
            {
                foreach (JsonProperty language in locale.EnumerateObject())
                {
                    Dictionary<string, string> strings = new Dictionary<string, string>();
                    foreach (JsonProperty entry in language.Value.EnumerateObject())
                    {
                        if (entry.Value.ValueKind == JsonValueKind.String)
                        {
                            strings[entry.Name] = entry.Value.GetString() ?? "";
                        }
                    }
                    content.Locale[language.Name] = strings;
                }
            }
        }

        string grantsPath = Path.Combine(folder, "grants.json");
        if (File.Exists(grantsPath))
        {
            GrantsFile? grants = JsonSerializer.Deserialize<GrantsFile>(File.ReadAllText(grantsPath));
            if (grants != null)
            {
                content.Grants = grants.Offers ?? new Dictionary<string, OfferGrant>();
            }
        }

        FillGaps(content);
        if (content.Addon != null)
        {
            ApplyPriceOverrides(content);
            KeepAfterStoreTabs(content);
        }

        return content;
    }

    private static void FillGaps(ExtensionContent content)
    {
        foreach (KeyValuePair<string, OfferGrant> entry in content.Grants)
        {
            OfferGrant grant = entry.Value ?? throw new InvalidDataException("grants.json: offer " + entry.Key + " is empty");
            grant.Name ??= "";
            grant.Kind ??= "";
            grant.Customizations ??= new List<CustomizationGrant>();
            grant.CoveredOffers ??= new List<string>();
            grant.Items ??= new List<ItemGrant>();
            grant.Tokens ??= new Dictionary<string, int>();
            grant.Custom ??= new List<CustomKindUse>();
            if (grant.Requirements != null)
            {
                grant.Requirements.Traders ??= new List<TraderRequirement>();
                grant.Requirements.OwnedOffers ??= new List<string>();
                grant.Requirements.Custom ??= new List<CustomKindUse>();
            }
        }
    }

    private static void KeepAfterStoreTabs(ExtensionContent content)
    {
        HashSet<string> ownTabs = new HashSet<string>();
        foreach (JsonElement tab in content.Menu)
        {
            ownTabs.Add(StoreCatalog.GetString(tab, "id"));
        }

        for (int i = 0; i < content.Menu.Count; i++)
        {
            JsonElement tab = content.Menu[i];
            if (tab.ValueKind != JsonValueKind.Object || ownTabs.Contains(StoreCatalog.GetString(tab, "parentId")))
            {
                continue;
            }

            int order = 0;
            if (tab.TryGetProperty("order", out JsonElement value) && value.ValueKind == JsonValueKind.Number)
            {
                value.TryGetInt32(out order);
            }
            if (order >= FirstAddonOrder)
            {
                continue;
            }

            Dictionary<string, object> changed = new Dictionary<string, object>();
            foreach (JsonProperty property in tab.EnumerateObject())
            {
                changed[property.Name] = property.Value;
            }
            changed["order"] = FirstAddonOrder;
            content.Menu[i] = JsonSerializer.SerializeToElement(changed);
        }
    }

    private void ApplyPriceOverrides(ExtensionContent content)
    {
        for (int i = 0; i < content.Prices.Count; i++)
        {
            JsonElement price = content.Prices[i];
            if (
                price.ValueKind != JsonValueKind.Object
                || !price.TryGetProperty("id", out JsonElement id)
                || id.ValueKind != JsonValueKind.String
            )
            {
                continue;
            }

            if (!addons.Overrides.Prices!.TryGetValue(id.GetString() ?? "", out int amount) || amount < 1)
            {
                continue;
            }

            Dictionary<string, object> changed = new Dictionary<string, object>();
            foreach (JsonProperty property in price.EnumerateObject())
            {
                changed[property.Name] = property.Value;
            }
            changed["amount"] = amount;
            changed["amountWithDiscount"] = amount;
            changed["multiplier"] = 1;
            content.Prices[i] = JsonSerializer.SerializeToElement(changed);
        }
    }

    private static void ReadList(JsonElement root, string name, List<JsonElement> into)
    {
        if (!root.TryGetProperty(name, out JsonElement list) || list.ValueKind != JsonValueKind.Array)
        {
            return;
        }

        foreach (JsonElement item in list.EnumerateArray())
        {
            into.Add(item.Clone());
        }
    }
}
