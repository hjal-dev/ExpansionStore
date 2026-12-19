using System.Text.Json;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Hideout;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Services.Locales;
using SPTarkov.Server.Core.Utils;
using Path = System.IO.Path;

namespace ExpansionStore.Server;

[Injectable(TypePriority = int.MaxValue)]
public class ApiSnapshot(
    ModSettings settings,
    StoreCatalog catalog,
    StoreAddons addons,
    StoreApi api,
    ExpansionStore.Server.Shop.TarcoinStoreService storePage,
    TemplateTable templateTable,
    GlobalTable globalTable,
    HideoutTable hideoutTable,
    TradersTable tradersTable,
    GiftService giftService,
    WeaponPresets weaponPresets,
    TokenOffers tokenOffers,
    CodeAddons codeAddons,
    HideoutKits hideoutKits,
    LocaleService localeService,
    JsonUtil jsonUtil,
    ISptLogger<ApiSnapshot> logger
) : IOnLoad
{
    private const string OtherCategory = "other";

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        if (!settings.Config.WriteApiSnapshot)
        {
            return Task.CompletedTask;
        }

        try
        {
            ApiSnapshotFile file = Build();

            string folder = Path.Combine(settings.ModFolder, "api");
            Directory.CreateDirectory(folder);
            string path = Path.Combine(folder, "snapshot.json");
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonSerializer.Serialize(file));
            File.Move(temporary, path, true);

            string pagePath = Path.Combine(folder, "storepage.json");
            File.WriteAllText(pagePath + ".tmp", jsonUtil.Serialize(storePage.BuildForStudio()) ?? "{}");
            File.Move(pagePath + ".tmp", pagePath, true);
        }
        catch (Exception error)
        {
            logger.Error("[ExpansionStore] couldn't write the app data: " + error);
        }

        return Task.CompletedTask;
    }

    private ApiSnapshotFile Build()
    {
        Dictionary<string, string> locale = localeService.GetLocaleDb("en");
        ApiSnapshotFile file = new ApiSnapshotFile();
        file.StoreVersion = addons.StoreVersion;
        file.WrittenAt = DateTime.UtcNow.ToString("o");

        AddItems(file, locale);
        AddPresets(file, locale);
        AddCustomizations(file, locale);
        AddLists(file, locale);
        AddStore(file);

        file.RewardKinds = api.GetRewards();
        file.RequirementKinds = api.GetRequirements();
        AddPictures(file, weaponPresets.FindImages());
        AddPictures(file, tokenOffers.FindImages());
        AddAddonPictures(file);
        file.UpgradeKits = hideoutKits.UpgradeKits();
        file.CraftKits = hideoutKits.CraftKits();
        return file;
    }

    private void AddAddonPictures(ApiSnapshotFile file)
    {
        foreach (AddonInfo addon in addons.GetAll())
        {
            if (addon.Problem != null || addon.Disabled)
            {
                continue;
            }

            if (addon.FromCode)
            {
                AddPictures(file, codeAddons.FindImages(addon));
                continue;
            }

            string folder = Path.Combine(addon.Folder, "images");
            if (!Directory.Exists(folder))
            {
                continue;
            }

            foreach (string picture in Directory.GetFiles(folder))
            {
                file.Pictures[Path.GetFileNameWithoutExtension(picture)] = Path.GetRelativePath(settings.ModFolder, picture)
                    .Replace('\\', '/');
            }
        }
    }

    private void AddPictures(ApiSnapshotFile file, List<KeyValuePair<string, string>> images)
    {
        foreach (KeyValuePair<string, string> image in images)
        {
            file.Pictures[image.Key] = Path.GetRelativePath(settings.ModFolder, image.Value).Replace('\\', '/');
        }
    }

    private void AddItems(ApiSnapshotFile file, Dictionary<string, string> locale)
    {
        foreach (HandbookCategory category in templateTable.Handbook.Categories)
        {
            SnapshotCategory entry = new SnapshotCategory();
            entry.Id = category.Id.ToString();
            entry.ParentId = category.ParentId.HasValue && !category.ParentId.Value.IsEmpty ? category.ParentId.Value.ToString() : null;
            entry.Name = Text(locale, entry.Id, "Unnamed category");
            file.Categories.Add(entry);
        }

        SnapshotCategory other = new SnapshotCategory();
        other.Id = OtherCategory;
        other.Name = "Not in the handbook";
        file.Categories.Add(other);

        Dictionary<string, HandbookItem> handbook = new Dictionary<string, HandbookItem>();
        foreach (HandbookItem item in templateTable.Handbook.Items)
        {
            handbook[item.Id.ToString()] = item;
        }

        HashSet<string> vanilla = ReadVanillaIds("items.json");

        foreach (KeyValuePair<MongoId, TemplateItem> pair in templateTable.Items)
        {
            TemplateItem template = pair.Value;
            if (template.Type != "Item")
            {
                continue;
            }

            string id = pair.Key.ToString();
            if (ContentBackportCoin.IsHidden(id))
            {
                continue;
            }

            SnapshotItem item = new SnapshotItem();
            item.Id = id;
            item.Name = Text(locale, id + " Name", template.Name ?? id);
            item.ShortName = Text(locale, id + " ShortName", "");
            item.MaxStack = Math.Max(1, template.Properties?.StackMaxSize ?? 1);
            item.QuestItem = template.Properties?.QuestItem == true;
            item.Modded = vanilla.Count > 0 && !vanilla.Contains(id);
            item.CategoryId = OtherCategory;
            if (handbook.TryGetValue(id, out HandbookItem? entry))
            {
                item.CategoryId = entry.ParentId.ToString();
                item.Price = entry.Price ?? 0;
            }

            file.Items.Add(item);
        }
    }

    private void AddPresets(ApiSnapshotFile file, Dictionary<string, string> locale)
    {
        foreach (KeyValuePair<MongoId, Preset> pair in globalTable.ItemPresets)
        {
            Preset preset = pair.Value;
            if (preset.Items == null || preset.Items.Count < 2)
            {
                continue;
            }

            string? json = jsonUtil.Serialize(preset.Items);
            if (json == null)
            {
                continue;
            }

            SnapshotPreset entry = new SnapshotPreset();
            entry.Id = pair.Key.ToString();
            entry.Tpl = preset.Items[0].Template.ToString();
            entry.IsDefault = preset.Encyclopedia.HasValue && !preset.Encyclopedia.Value.IsEmpty;
            string itemName = Text(locale, entry.Tpl + " Name", preset.Name ?? entry.Tpl);
            string presetName = Text(locale, entry.Id, "");
            entry.Name = presetName.Length > 0 ? itemName + " - " + presetName : itemName;
            using (JsonDocument document = JsonDocument.Parse(json))
            {
                entry.Items = document.RootElement.Clone();
            }
            file.Presets.Add(entry);
        }
    }

    internal static readonly Dictionary<string, KeyValuePair<string, string>> CustomizationGroups = new Dictionary<
        string,
        KeyValuePair<string, string>
    >
    {
        { "5cd944ca1388ce03a44dc2a4", new KeyValuePair<string, string>("suite", "Uppers") },
        { "5cd944d01388ce000a659df9", new KeyValuePair<string, string>("suite", "Lowers") },
        { "5fc100cf95572123ae738483", new KeyValuePair<string, string>("voice", "Voices") },
        { "5cc085e214c02e000c6bea67", new KeyValuePair<string, string>("head", "Heads") },
        { "6751848eba5968fd800a01d6", new KeyValuePair<string, string>("gesture", "Gestures") },
        { "6746fafabafff8500804880e", new KeyValuePair<string, string>("dogTag", "Dogtags") },
        { "675ff48ce8d2356707079617", new KeyValuePair<string, string>("mannequinPose", "Mannequin poses") },
        { "67584ea0ff58ff0e7909e435", new KeyValuePair<string, string>("environment", "Menu backgrounds") },
        { "67373f170eca6e03ab0d5391", new KeyValuePair<string, string>("floor", "Hideout floors") },
        { "67373f1e5a5ee73f2a081baf", new KeyValuePair<string, string>("wall", "Hideout walls") },
        { "673b3f595bf6b605c90fcdc2", new KeyValuePair<string, string>("ceiling", "Hideout ceilings") },
        { "67373f330eca6e03ab0d5394", new KeyValuePair<string, string>("shootingRangeMark", "Shooting range marks") },
        { "67373f286cadad262309e862", new KeyValuePair<string, string>("light", "Hideout lights") },
    };

    private void AddCustomizations(ApiSnapshotFile file, Dictionary<string, string> locale)
    {
        HashSet<string> vanilla = ReadVanillaIds("customization.json");

        foreach (KeyValuePair<MongoId, CustomizationItem> pair in templateTable.Customization)
        {
            CustomizationItem item = pair.Value;
            if (item.Type != "Item" || !CustomizationGroups.TryGetValue(item.Parent ?? "", out KeyValuePair<string, string> group))
            {
                continue;
            }

            SnapshotCustomization entry = new SnapshotCustomization();
            entry.Id = pair.Key.ToString();
            entry.Name = Text(locale, entry.Id + " Name", item.Name ?? entry.Id);
            entry.Type = group.Key;
            entry.Group = group.Value;
            entry.Side = item.Properties?.Side == null ? "" : string.Join(", ", item.Properties.Side);
            entry.Modded = vanilla.Count > 0 && !vanilla.Contains(entry.Id);

            if (entry.Side == "Savage")
            {
                continue;
            }

            file.Customizations.Add(entry);
        }
    }

    private static string PriceText(TraderAssort assort, MongoId assortId)
    {
        if (
            assort.BarterScheme == null
            || !assort.BarterScheme.TryGetValue(assortId, out List<List<BarterScheme>>? schemes)
            || schemes.Count == 0
        )
        {
            return "";
        }

        List<BarterScheme> first = schemes[0];
        if (first.Count == 1)
        {
            string tpl = first[0].Template.ToString();
            string currency =
                tpl == "5449016a4bdc2d6f028b456f" ? "RUB"
                : tpl == "5696686a4bdc2da3298b456a" ? "USD"
                : tpl == "569668774bdc2da2298b4568" ? "EUR"
                : "";
            if (currency.Length > 0)
            {
                return Math.Round(first[0].Count ?? 0) + " " + currency;
            }
        }

        return "barter";
    }

    private void AddLists(ApiSnapshotFile file, Dictionary<string, string> locale)
    {
        foreach (KeyValuePair<string, Gift> gift in giftService.GetGifts())
        {
            file.Gifts.Add(new SnapshotEntry { Id = gift.Key, Name = gift.Key });
        }

        foreach (KeyValuePair<MongoId, Trader> trader in tradersTable)
        {
            string id = trader.Key.ToString();
            file.Traders.Add(new SnapshotEntry { Id = id, Name = Text(locale, id + " Nickname", trader.Value.Base?.Nickname ?? id) });
            if (id == "579dc571d53a0658a154fbec" || trader.Value.Assort?.Items == null)
            {
                continue;
            }
            foreach (Item item in trader.Value.Assort.Items)
            {
                if (item.ParentId != "hideout")
                {
                    continue;
                }
                file.TraderOffers.Add(
                    new SnapshotTraderOffer
                    {
                        Trader = id,
                        Id = item.Id.ToString(),
                        Tpl = item.Template.ToString(),
                        Price = PriceText(trader.Value.Assort, item.Id),
                    }
                );
            }
        }

        foreach (KeyValuePair<MongoId, Quest> quest in templateTable.Quests)
        {
            string id = quest.Key.ToString();
            file.Quests.Add(new SnapshotEntry { Id = id, Name = Text(locale, id + " name", quest.Value.QuestName ?? id) });
        }

        foreach (HideoutArea area in hideoutTable.Areas)
        {
            if (area.Type == null || area.Stages == null)
            {
                continue;
            }

            SnapshotArea entry = new SnapshotArea();
            entry.Id = (int)area.Type.Value;
            entry.Name = HideoutKits.AreaName(entry.Id);
            foreach (string stage in area.Stages.Keys)
            {
                if (int.TryParse(stage, out int level) && level > entry.MaxLevel)
                {
                    entry.MaxLevel = level;
                }
            }
            file.HideoutAreas.Add(entry);
        }

        foreach (KeyValuePair<string, string> token in TokenService.Names)
        {
            file.Tokens.Add(new SnapshotEntry { Id = token.Key, Name = token.Value });
        }
    }

    private void AddStore(ApiSnapshotFile file)
    {
        Dictionary<string, string> tabAddons = new Dictionary<string, string>();
        Dictionary<string, string> offerAddons = new Dictionary<string, string>();
        Dictionary<string, List<string>> filledBy = new Dictionary<string, List<string>>();
        foreach (ExtensionContent extension in catalog.GetExtensions())
        {
            if (extension.Addon == null)
            {
                continue;
            }

            foreach (JsonElement tab in extension.Menu)
            {
                tabAddons[StoreCatalog.GetString(tab, "id")] = extension.Addon.Id;
            }
            foreach (string offerId in extension.Grants.Keys)
            {
                offerAddons[offerId] = extension.Addon.Id;
            }
            foreach (JsonElement placement in extension.Placements)
            {
                AddFiller(filledBy, StoreCatalog.GetString(placement, "tabId"), extension.Addon.Id);
            }
            foreach (JsonElement tab in extension.Menu)
            {
                AddFiller(filledBy, StoreCatalog.GetString(tab, "parentId"), extension.Addon.Id);
            }
        }

        CatalogResponse store = catalog.GetCatalog("en");
        foreach (JsonElement tab in store.Menu)
        {
            SnapshotTab entry = new SnapshotTab();
            entry.Id = StoreCatalog.GetString(tab, "id");
            if (StoreLayout.IsRemoved(entry.Id))
            {
                continue;
            }
            string parentId = StoreCatalog.GetString(tab, "parentId");
            entry.ParentId = StoreLayout.ParentFor(entry.Id, parentId.Length > 0 ? parentId : null);
            entry.Name = Text(store.Locale, StoreCatalog.GetString(tab, "nameKey"), entry.Id);
            if (
                tab.TryGetProperty("order", out JsonElement order)
                && order.ValueKind == JsonValueKind.Number
                && order.TryGetInt32(out int number)
            )
            {
                entry.Order = number;
            }
            entry.Order = StoreLayout.OrderFor(entry.Id, entry.Order);
            entry.IconUrl = StoreCatalog.GetString(tab, "iconUrl");
            entry.SelectedIconUrl = StoreCatalog.GetString(tab, "selectedIconUrl");
            entry.AddonId = tabAddons.GetValueOrDefault(entry.Id);
            entry.OpenForCards = StorePlacements.IsOpen(entry.Id);
            entry.HiddenUntilFilled = StoreOptionalTabs.IsOptional(entry.Id);
            entry.FilledBy = filledBy.GetValueOrDefault(entry.Id) ?? new List<string>();
            file.Tabs.Add(entry);
        }

        foreach (KeyValuePair<string, OfferAvailability> pair in store.Availability)
        {
            OfferGrant? grant = catalog.GetGrant(pair.Key);
            SnapshotOffer offer = new SnapshotOffer();
            offer.Id = pair.Key;
            offer.Name = grant != null && grant.Name.Length > 0 ? grant.Name : pair.Key;
            offer.Price = pair.Value.Price;
            offer.Purchasable = pair.Value.Purchasable;
            offer.Reason = pair.Value.Reason;
            offer.AddonId = offerAddons.GetValueOrDefault(pair.Key);
            file.Offers.Add(offer);
        }

        foreach (AddonInfo addon in addons.GetAll())
        {
            SnapshotAddon entry = new SnapshotAddon();
            entry.Id = addon.Id;
            entry.Name = addon.Name;
            entry.Author = addon.Author ?? "";
            entry.Version = addon.Version ?? "";
            entry.Folder = addon.FromCode ? "" : addon.Folder;
            entry.FromCode = addon.FromCode;
            entry.Disabled = addon.Disabled;
            entry.Problem = addon.Problem;
            file.Addons.Add(entry);
        }
    }

    private static void AddFiller(Dictionary<string, List<string>> filledBy, string tabId, string addonId)
    {
        string? parentId = StoreLayout.ParentFor(tabId, null);
        foreach (string id in new string[] { tabId, parentId ?? "", StoreOptionalTabs.ParentOf(tabId) })
        {
            if (id.Length == 0)
            {
                continue;
            }

            if (!filledBy.TryGetValue(id, out List<string>? list))
            {
                list = new List<string>();
                filledBy[id] = list;
            }
            if (!list.Contains(addonId))
            {
                list.Add(addonId);
            }
        }
    }

    private HashSet<string> ReadVanillaIds(string fileName)
    {
        HashSet<string> ids = new HashSet<string>();
        try
        {
            string path = Path.Combine(AppContext.BaseDirectory, "SPT_Data", "database", "templates", fileName);
            using (JsonDocument document = JsonDocument.Parse(File.ReadAllText(path)))
            {
                foreach (JsonProperty property in document.RootElement.EnumerateObject())
                {
                    ids.Add(property.Name);
                }
            }
        }
        catch (Exception error)
        {
            logger.Warning(
                "[ExpansionStore] couldn't read SPT's own " + fileName + ", the app won't mark modded entries: " + error.Message
            );
        }

        return ids;
    }

    private static string Text(Dictionary<string, string> locale, string key, string fallback)
    {
        if (locale.TryGetValue(key, out string? text) && !string.IsNullOrWhiteSpace(text))
        {
            return text.Trim();
        }

        return fallback;
    }
}
