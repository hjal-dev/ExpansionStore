using System.Text.Json;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Commerce;

namespace ExpansionStore.Server;

[Injectable(InjectionType.Singleton)]
public partial class StoreCatalog(
    ModSettings settings,
    StoreExtensions extensions,
    TemplateTable templateTable,
    GiftService giftService,
    StoreApi api,
    ISptLogger<StoreCatalog> logger
)
{
    private static readonly HashSet<string> HiddenTabs = new HashSet<string>
    {
        "69cba58925b5e944b4d5116e",
        "6a22dbe90b05431dfebe972c",
        "69fdbdce62f4875f5b27091f",
        "6abcf98777f3ce13a15b8e9a",
    };

    private readonly object _loadLock = new object();
    private bool _loaded;

    private List<JsonElement> _menu = new List<JsonElement>();
    private List<JsonElement> _pages = new List<JsonElement>();
    private List<JsonElement> _offers = new List<JsonElement>();
    private List<JsonElement> _prices = new List<JsonElement>();
    private Dictionary<string, Dictionary<string, string>> _locale = new Dictionary<string, Dictionary<string, string>>();
    private Dictionary<string, OfferGrant> _grants = new Dictionary<string, OfferGrant>();
    private Dictionary<string, OfferAvailability> _availability = new Dictionary<string, OfferAvailability>();
    private List<string> _missingImages = new List<string>();

    private List<ExtensionContent> _extensions = new List<ExtensionContent>();

    public string ModFolderWwwRoot
    {
        get { return Path.Combine(settings.ModFolder, "wwwroot"); }
    }

    public string StoreFolder
    {
        get { return Path.Combine(settings.ModFolder, "store"); }
    }

    public CatalogResponse GetCatalog(string? language)
    {
        EnsureLoaded();

        CatalogResponse response = new CatalogResponse();
        response.Language = PickLanguage(language);
        response.Menu = _menu;
        response.Pages = api.HasLiveChanges ? WithoutHiddenCards(_pages) : _pages;
        response.Offers = _offers;
        response.Prices = api.HasLiveChanges ? WithLivePrices(_prices) : _prices;
        response.Locale = BuildLocale(response.Language);
        response.Availability = _availability;
        if (api.HasLiveChanges)
        {
            response.Availability = new Dictionary<string, OfferAvailability>();
            foreach (string id in _availability.Keys)
            {
                response.Availability[id] = GetAvailability(id)!;
            }
        }
        response.MissingImages = _missingImages;
        return response;
    }

    public bool IsLoaded
    {
        get { return _loaded; }
    }

    public List<ExtensionContent> GetExtensions()
    {
        EnsureLoaded();
        return _extensions;
    }

    public OfferGrant? GetGrant(string offerId)
    {
        EnsureLoaded();

        if (_grants.TryGetValue(offerId, out OfferGrant? grant))
        {
            return grant;
        }

        return null;
    }

    public Dictionary<string, OfferGrant> GetAllGrants()
    {
        EnsureLoaded();
        return _grants;
    }

    public List<string> GetOffersOwnedByUnlocks(HashSet<string> unlockedIds)
    {
        EnsureLoaded();

        List<string> owned = new List<string>();

        foreach (KeyValuePair<string, OfferGrant> entry in _grants)
        {
            OfferGrant grant = entry.Value;
            if (grant.Countable || grant.StashRows > 0 || grant.Customizations.Count == 0)
            {
                continue;
            }

            bool hasAll = true;
            foreach (CustomizationGrant customization in grant.Customizations)
            {
                if (!unlockedIds.Contains(customization.Id))
                {
                    hasAll = false;
                    break;
                }
            }

            if (hasAll)
            {
                owned.Add(entry.Key);
            }
        }

        return owned;
    }

    public List<string> GetOffersOwnedByGifts(HashSet<string> receivedGiftIds)
    {
        EnsureLoaded();

        List<string> owned = new List<string>();

        foreach (KeyValuePair<string, OfferGrant> entry in _grants)
        {
            OfferGrant grant = entry.Value;
            if (grant.Countable || grant.Gift == null)
            {
                continue;
            }

            if (receivedGiftIds.Contains(grant.Gift))
            {
                owned.Add(entry.Key);
            }
        }

        return owned;
    }

    public OfferAvailability? GetAvailability(string offerId)
    {
        EnsureLoaded();

        if (!_availability.TryGetValue(offerId, out OfferAvailability? availability))
        {
            return null;
        }

        if (!availability.Purchasable)
        {
            return availability;
        }

        if (api.IsHidden(offerId))
        {
            return new OfferAvailability { Price = availability.Price, Reason = "It isn't for sale right now" };
        }

        LivePrice? live = GetLivePrice(offerId);
        if (live != null)
        {
            return new OfferAvailability { Price = live.Price, Purchasable = true };
        }

        return availability;
    }

    public LivePrice? GetLivePrice(string offerId)
    {
        LivePrice? live = api.FindLivePrice(offerId);
        return live != null && !extensions.HasOwnPrice(offerId) ? live : null;
    }

    private List<JsonElement> WithLivePrices(List<JsonElement> prices)
    {
        List<JsonElement> result = new List<JsonElement>();
        foreach (JsonElement price in prices)
        {
            LivePrice? live = GetLivePrice(GetString(price, "id"));
            if (live == null)
            {
                result.Add(price);
                continue;
            }

            result.Add(
                JsonSerializer.SerializeToElement(
                    new Dictionary<string, object>
                    {
                        { "id", GetString(price, "id") },
                        { "amount", Math.Max(live.Price, live.OldPrice) },
                        { "amountWithDiscount", live.Price },
                        { "multiplier", 1 },
                        { "status", "AVAILABLE" },
                    }
                )
            );
        }

        return result;
    }

    private List<JsonElement> WithoutHiddenCards(List<JsonElement> pages)
    {
        List<JsonElement> result = new List<JsonElement>();
        foreach (JsonElement page in pages)
        {
            List<JsonElement> blocks = new List<JsonElement>();
            int hidden = 0;
            if (page.TryGetProperty("blocks", out JsonElement all) && all.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement block in all.EnumerateArray())
                {
                    if (api.IsHidden(GetString(block, "offerId")))
                    {
                        hidden++;
                    }
                    else
                    {
                        blocks.Add(block);
                    }
                }
            }

            if (hidden == 0)
            {
                result.Add(page);
                continue;
            }

            Dictionary<string, object> changed = new Dictionary<string, object>();
            foreach (JsonProperty property in page.EnumerateObject())
            {
                changed[property.Name] = property.Value;
            }
            changed["blocks"] = blocks;
            result.Add(JsonSerializer.SerializeToElement(changed));
        }

        return result;
    }

    private string PickLanguage(string? language)
    {
        if (!string.IsNullOrEmpty(language) && _locale.ContainsKey(language))
        {
            return language;
        }

        return "en";
    }

    private Dictionary<string, string> BuildLocale(string language)
    {
        Dictionary<string, string> result = new Dictionary<string, string>();

        if (_locale.TryGetValue("en", out Dictionary<string, string>? english))
        {
            foreach (KeyValuePair<string, string> entry in english)
            {
                result[entry.Key] = entry.Value;
            }
        }

        if (language != "en" && _locale.TryGetValue(language, out Dictionary<string, string>? chosen))
        {
            foreach (KeyValuePair<string, string> entry in chosen)
            {
                if (!string.IsNullOrEmpty(entry.Value))
                {
                    result[entry.Key] = entry.Value;
                }
            }
        }

        return result;
    }

    public static string GetString(JsonElement element, string name)
    {
        if (
            element.ValueKind == JsonValueKind.Object
            && element.TryGetProperty(name, out JsonElement value)
            && value.ValueKind == JsonValueKind.String
        )
        {
            return value.GetString() ?? "";
        }

        return "";
    }
}
