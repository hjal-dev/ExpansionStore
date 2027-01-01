using System.Text.Json;
using System.Text.Json.Serialization;
using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Profile;

namespace ExpansionStore.Server;

public class StoreGlobalData
{
    [JsonPropertyName("sold")]
    public Dictionary<string, int> Sold { get; set; } = new Dictionary<string, int>();

    [JsonPropertyName("codeUses")]
    public Dictionary<string, int> CodeUses { get; set; } = new Dictionary<string, int>();
}

[Injectable(InjectionType.Singleton)]
public class CardRules(ModSettings settings, StoreApi api, StoreCatalog catalog, RandomSales randomSales, ISptLogger<CardRules> logger)
{
    private readonly object _lock = new object();
    private StoreGlobalData? _global;
    private bool _globalUnreadable;

    private string GlobalPath
    {
        get { return Path.Combine(settings.DataFolder, "store-global.json"); }
    }

    public bool HasRules(string offerId)
    {
        StoreCard? card = api.FindCard(offerId);
        return card != null
            && (
                card.PerPlayerLimit > 0 || card.CooldownTime > TimeSpan.Zero || card.Stock > 0 || card.From.HasValue || card.Until.HasValue
            );
    }

    public bool IsGone(string offerId, DateTime now)
    {
        StoreCard? card = api.FindCard(offerId);
        return card != null && card.Until.HasValue && card.Until.Value <= now;
    }

    public string? GetBlockReason(string offerId, LedgerData data, DateTime now)
    {
        StoreCard? card = api.FindCard(offerId);
        if (card == null)
        {
            return null;
        }

        if (card.From.HasValue && card.From.Value > now)
        {
            return "Available in " + ExchangeLimiter.FormatWait(card.From.Value - now);
        }

        if (card.Until.HasValue && card.Until.Value <= now)
        {
            return "No longer available";
        }

        if (card.Stock > 0)
        {
            int? sold = GetSold(offerId);
            if (sold == null)
            {
                return "The stock can't be checked right now";
            }

            if (sold.Value >= card.Stock)
            {
                return "Sold out";
            }
        }

        if (card.PerPlayerLimit > 0 && CountBought(data, offerId) >= card.PerPlayerLimit)
        {
            return "Limit reached";
        }

        if (card.CooldownTime > TimeSpan.Zero && data.LastBought.TryGetValue(offerId, out string? last))
        {
            if (DateTime.TryParse(last, null, System.Globalization.DateTimeStyles.RoundtripKind, out DateTime lastTime))
            {
                DateTime again = lastTime.ToUniversalTime() + card.CooldownTime;
                if (again > now)
                {
                    return "Available again in " + ExchangeLimiter.FormatWait(again - now);
                }
            }
        }

        return null;
    }

    public string? GetInfo(string offerId, LedgerData data, DateTime now)
    {
        StoreCard? card = api.FindCard(offerId);
        if (card == null)
        {
            return null;
        }

        List<string> parts = new List<string>();
        int? sold = card.Stock > 0 ? GetSold(offerId) : null;
        if (sold != null)
        {
            parts.Add(Math.Max(0, card.Stock - sold.Value) + " left");
        }

        if (card.PerPlayerLimit > 0)
        {
            int left = Math.Max(0, card.PerPlayerLimit - CountBought(data, offerId));
            parts.Add(left + " of " + card.PerPlayerLimit + " left for you");
        }

        if (card.Until.HasValue)
        {
            parts.Add("Ends in " + ExchangeLimiter.FormatWait(card.Until.Value - now));
        }

        return parts.Count == 0 ? null : string.Join(" · ", parts);
    }

    public int GetPrice(MongoId sessionId, SptProfile? profile, LedgerData? data, string offerId, int sharedPrice, bool exchange)
    {
        int price = sharedPrice;
        StoreCard? card = api.FindCard(offerId);
        if (card != null && card.PriceFor != null && profile != null)
        {
            PmcData? pmc = profile.CharacterData?.PmcData;
            StorePlayer player = new StorePlayer(sessionId, profile, pmc?.Info?.Level ?? 0, pmc?.Info?.PrestigeLevel ?? 0);
            try
            {
                int own = card.PriceFor(player);
                if (own >= 0)
                {
                    price = own;
                }
            }
            catch (Exception error)
            {
                logger.Warning("[ExpansionStore] PriceFor on card '" + card.Id + "' of '" + card.AddonId + "' failed: " + error.Message);
            }
        }

        if (exchange)
        {
            return price;
        }

        int sale = GetSalePercent(offerId);
        if (sale > 0 && price > 0)
        {
            price = Math.Max(1, price * (100 - sale) / 100);
        }

        int discount = data == null ? 0 : GetDiscountPercent(data);
        if (discount > 0 && price > 0)
        {
            price = Math.Max(0, price * (100 - discount) / 100);
        }

        return price;
    }

    public int GetSalePercent(string offerId)
    {
        int best = randomSales.GetPercent(offerId, DateTime.UtcNow);
        foreach (StoreSale sale in api.GetSales())
        {
            if (sale.Percent > best && InSale(sale, offerId))
            {
                best = sale.Percent;
            }
        }

        return best;
    }

    private bool InSale(StoreSale sale, string offerId)
    {
        if (api.IsCodeAddon(sale.AddonId))
        {
            StoreCard? card = api.FindCard(offerId);
            if (card == null || card.AddonId != sale.AddonId)
            {
                return false;
            }

            if (sale.TabId.Length == 0)
            {
                return true;
            }

            foreach (StoreCard tabCard in api.GetTabCards(sale.AddonId, sale.TabId))
            {
                if (tabCard.OfferId == offerId)
                {
                    return true;
                }
            }

            return false;
        }

        foreach (ExtensionContent extension in catalog.GetExtensions())
        {
            if (extension.Addon == null || extension.Addon.Id != sale.AddonId)
            {
                continue;
            }

            if (sale.TabId.Length == 0)
            {
                return HasId(extension.Offers, offerId);
            }

            string pageId = "";
            foreach (JsonElement tab in extension.Menu)
            {
                if (StoreCatalog.GetString(tab, "id") == sale.TabId)
                {
                    pageId = StoreCatalog.GetString(tab, "pageId");
                }
            }

            foreach (JsonElement page in extension.Pages)
            {
                if (pageId.Length == 0 || StoreCatalog.GetString(page, "id") != pageId)
                {
                    continue;
                }

                if (page.TryGetProperty("blocks", out JsonElement blocks) && blocks.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement block in blocks.EnumerateArray())
                    {
                        if (StoreCatalog.GetString(block, "offerId") == offerId)
                        {
                            return true;
                        }
                    }
                }
            }
        }

        return false;
    }

    public string FindAddonOf(string offerId)
    {
        foreach (ExtensionContent extension in catalog.GetExtensions())
        {
            if (extension.Addon != null && HasId(extension.Offers, offerId))
            {
                return extension.Addon.Id;
            }
        }

        return "";
    }

    private static bool HasId(List<JsonElement> items, string id)
    {
        foreach (JsonElement item in items)
        {
            if (StoreCatalog.GetString(item, "id") == id)
            {
                return true;
            }
        }

        return false;
    }

    public int GetDiscountPercent(LedgerData data)
    {
        if (string.IsNullOrEmpty(data.DiscountCode))
        {
            return 0;
        }

        DiscountCode? code = api.FindCode(data.DiscountCode);
        if (code == null || (code.Until.HasValue && code.Until.Value <= DateTime.UtcNow))
        {
            return 0;
        }

        return code.Percent;
    }

    public string? RedeemCode(LedgerData data, string text)
    {
        DiscountCode? code = api.FindCode(text);
        if (code == null)
        {
            return "That code doesn't exist";
        }

        if (code.Until.HasValue && code.Until.Value <= DateTime.UtcNow)
        {
            return "That code has run out";
        }

        if (data.UsedCodes.Contains(code.Code))
        {
            return "You already used that code";
        }

        if (data.DiscountCode == code.Code)
        {
            return "That code is already waiting for your next purchase";
        }

        lock (_lock)
        {
            StoreGlobalData? global = LoadGlobal();
            if (global == null)
            {
                return "Codes can't be checked right now, try again";
            }

            global.CodeUses.TryGetValue(code.Code, out int uses);
            if (code.MaxUses > 0 && uses >= code.MaxUses)
            {
                return "That code has been used up";
            }

            global.CodeUses[code.Code] = uses + 1;
            SaveGlobal(global);
        }

        data.DiscountCode = code.Code;
        data.UsedCodes.Add(code.Code);
        return null;
    }

    public bool TryTakeStock(string offerId)
    {
        StoreCard? card = api.FindCard(offerId);
        if (card == null || card.Stock <= 0)
        {
            return true;
        }

        lock (_lock)
        {
            StoreGlobalData? global = LoadGlobal();
            if (global == null)
            {
                return false;
            }

            global.Sold.TryGetValue(offerId, out int sold);
            if (sold >= card.Stock)
            {
                return false;
            }

            global.Sold[offerId] = sold + 1;
            SaveGlobal(global);
            return true;
        }
    }

    public void ReturnStock(string offerId)
    {
        StoreCard? card = api.FindCard(offerId);
        if (card == null || card.Stock <= 0)
        {
            return;
        }

        lock (_lock)
        {
            StoreGlobalData? global = LoadGlobal();
            if (global == null)
            {
                return;
            }

            global.Sold.TryGetValue(offerId, out int sold);
            global.Sold[offerId] = Math.Max(0, sold - 1);
            SaveGlobal(global);
        }
    }

    public void RecordPurchase(string offerId, LedgerData data, DateTime now, bool paid)
    {
        data.Bought.TryGetValue(offerId, out int count);
        data.Bought[offerId] = count + 1;
        data.LastBought[offerId] = now.ToString("o");
        if (paid && GetDiscountPercent(data) > 0)
        {
            data.DiscountCode = null;
        }
    }

    private static int CountBought(LedgerData data, string offerId)
    {
        data.Bought.TryGetValue(offerId, out int count);
        return count;
    }

    private int? GetSold(string offerId)
    {
        lock (_lock)
        {
            StoreGlobalData? global = LoadGlobal();
            if (global == null)
            {
                return null;
            }

            global.Sold.TryGetValue(offerId, out int sold);
            return sold;
        }
    }

    private StoreGlobalData? LoadGlobal()
    {
        if (_global != null)
        {
            return _global;
        }

        try
        {
            _global = File.Exists(GlobalPath) ? ReadGlobal() : new StoreGlobalData();
            _globalUnreadable = false;
        }
        catch (Exception error)
        {
            if (!_globalUnreadable)
            {
                _globalUnreadable = true;
                logger.Warning(
                    "[ExpansionStore] couldn't read store-global.json, so cards with a limited stock and discount codes wait until it can be read: "
                        + error.Message
                );
            }
        }

        return _global;
    }

    private StoreGlobalData ReadGlobal()
    {
        string text = File.ReadAllText(GlobalPath);
        try
        {
            return JsonSerializer.Deserialize<StoreGlobalData>(text) ?? new StoreGlobalData();
        }
        catch (JsonException)
        {
            File.Move(GlobalPath, GlobalPath + ".damaged", true);
            logger.Error(
                "[ExpansionStore] store-global.json is damaged, so sold stock and used codes start over. The old file is kept as store-global.json.damaged"
            );
            return new StoreGlobalData();
        }
    }

    private void SaveGlobal(StoreGlobalData global)
    {
        try
        {
            Directory.CreateDirectory(settings.DataFolder);
            string temp = GlobalPath + ".tmp";
            File.WriteAllText(temp, JsonSerializer.Serialize(global, new JsonSerializerOptions { WriteIndented = true }));
            File.Move(temp, GlobalPath, true);
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] couldn't save store-global.json: " + error.Message);
        }
    }
}
