using System.Reflection;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Reflection.Patching;
using SPTarkov.Server.Core.DI;
using SPTarkov.Server.Core.Extensions;
using SPTarkov.Server.Core.Helpers.Traders;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Spt.Tables;
using SPTarkov.Server.Core.Services.Locales;

namespace ExpansionStore.Server;

public class TraderUnlockRule
{
    public string OfferId { get; set; } = "";
    public TraderUnlockGrant Unlock { get; set; } = new TraderUnlockGrant();
}

[Injectable(TypePriority = OnLoadOrder.PostLoad)]
public class TraderUnlocks(
    StoreCatalog catalog,
    TarCoinLedger ledger,
    TradersTable traders,
    LocaleService localeService,
    ISptLogger<TraderUnlocks> logger
) : IOnLoad
{
    private const string Fence = "579dc571d53a0658a154fbec";

    private readonly HashSet<string> _warned = new HashSet<string>();

    public static TraderUnlocks? Instance { get; private set; }

    public Task OnLoadAsync(CancellationToken cancellationToken)
    {
        Instance = this;
        new TraderUnlockPatch().Enable();
        return Task.CompletedTask;
    }

    public List<TraderUnlockRule> RulesFor(string traderId)
    {
        List<TraderUnlockRule> rules = new List<TraderUnlockRule>();
        if (!catalog.IsLoaded)
        {
            return rules;
        }

        foreach (KeyValuePair<string, OfferGrant> entry in catalog.GetAllGrants())
        {
            foreach (TraderUnlockGrant unlock in entry.Value.TraderUnlocks)
            {
                if (unlock.Trader == traderId)
                {
                    rules.Add(new TraderUnlockRule { OfferId = entry.Key, Unlock = unlock });
                }
            }
        }

        return rules;
    }

    public TraderAssort Apply(MongoId sessionId, MongoId traderId, bool forFlea, TraderAssort assort)
    {
        string trader = traderId.ToString();
        if (trader == Fence || assort?.Items == null)
        {
            return assort!;
        }

        List<TraderUnlockRule> rules = RulesFor(trader);
        if (rules.Count == 0)
        {
            return assort;
        }

        HashSet<string> owned = new HashSet<string>();
        try
        {
            foreach (string offer in ledger.Load(sessionId.ToString()).OwnedOffers)
            {
                owned.Add(offer);
            }
        }
        catch (Exception)
        {
            return assort;
        }

        Dictionary<string, bool> unlocked = new Dictionary<string, bool>();
        HashSet<string> hideOnFlea = new HashSet<string>();
        foreach (TraderUnlockRule rule in rules)
        {
            List<string> assortIds = FindAssorts(assort, rule);
            if (assortIds.Count == 0)
            {
                Warn(trader, rule);
                continue;
            }

            foreach (string assortId in assortIds)
            {
                bool open = owned.Contains(rule.OfferId);
                unlocked[assortId] = unlocked.TryGetValue(assortId, out bool before) ? before || open : open;
                if (rule.Unlock.HideOnFlea)
                {
                    hideOnFlea.Add(assortId);
                }
            }
        }

        TraderAssort result = assort;
        foreach (KeyValuePair<string, bool> entry in unlocked)
        {
            if (entry.Value)
            {
                continue;
            }

            if (!forFlea || hideOnFlea.Contains(entry.Key))
            {
                result = result.RemoveItemFromAssort(new MongoId(entry.Key));
            }
        }

        return result;
    }

    public string Describe(OfferGrant grant)
    {
        Dictionary<string, string> locale = localeService.GetLocaleDb("en");
        string text = DescribeUnlock(grant.TraderUnlocks[0], locale);
        return grant.TraderUnlocks.Count > 1 ? text + " and " + (grant.TraderUnlocks.Count - 1) + " more" : text;
    }

    public List<KeyValuePair<string, string>> ListForCard(string offerId, string language)
    {
        List<KeyValuePair<string, string>> lines = new List<KeyValuePair<string, string>>();
        OfferGrant? grant = catalog.GetGrant(offerId);
        if (grant == null || grant.TraderUnlocks.Count == 0)
        {
            return lines;
        }

        Dictionary<string, string> locale = localeService.GetLocaleDb(language);
        foreach (TraderUnlockGrant unlock in grant.TraderUnlocks)
        {
            lines.Add(new KeyValuePair<string, string>(TraderName(unlock, locale), ItemName(unlock, locale)));
        }

        return lines;
    }

    public string DescribeUnlock(TraderUnlockGrant unlock, Dictionary<string, string> locale)
    {
        return "Unlocks at " + TraderName(unlock, locale) + ": " + ItemName(unlock, locale) + " (for RUB)";
    }

    private static string TraderName(TraderUnlockGrant unlock, Dictionary<string, string> locale)
    {
        return locale.TryGetValue(unlock.Trader + " Nickname", out string? nickname) ? nickname : unlock.Trader;
    }

    private string ItemName(TraderUnlockGrant unlock, Dictionary<string, string> locale)
    {
        string tpl = unlock.Item;
        if (tpl.Length == 0 && MongoId.IsValidMongoId(unlock.Trader) && MongoId.IsValidMongoId(unlock.Offer))
        {
            Trader? trader = traders.GetTrader(new MongoId(unlock.Trader));
            foreach (Item item in trader?.Assort?.Items ?? new List<Item>())
            {
                if (item.Id.ToString() == unlock.Offer)
                {
                    tpl = item.Template.ToString();
                    break;
                }
            }
        }

        return locale.TryGetValue(tpl + " Name", out string? name) ? name : (tpl.Length > 0 ? tpl : unlock.Offer);
    }

    private static List<string> FindAssorts(TraderAssort assort, TraderUnlockRule rule)
    {
        List<string> found = new List<string>();
        foreach (Item item in assort.Items)
        {
            if (item.ParentId != "hideout")
            {
                continue;
            }

            string id = item.Id.ToString();
            if (rule.Unlock.Offer.Length > 0 && id == rule.Unlock.Offer)
            {
                found.Add(id);
            }
            else if (rule.Unlock.Item.Length > 0 && item.Template.ToString() == rule.Unlock.Item)
            {
                found.Add(id);
            }
        }

        return found;
    }

    private void Warn(string trader, TraderUnlockRule rule)
    {
        string what = rule.Unlock.Offer.Length > 0 ? "offer " + rule.Unlock.Offer : "item " + rule.Unlock.Item;
        string key = rule.OfferId + "|" + trader + "|" + what;
        lock (_warned)
        {
            if (!_warned.Add(key))
            {
                return;
            }
        }

        string name = catalog.GetGrant(rule.OfferId)?.Name ?? rule.OfferId;
        logger.Warning("[ExpansionStore] card '" + name + "': trader " + trader + " doesn't sell " + what + ", nothing to unlock");
    }
}

public class TraderUnlockPatch : AbstractPatch
{
    protected override MethodBase? GetTargetMethod()
    {
        return typeof(TraderAssortHelper).GetMethod("GetAssort", BindingFlags.Public | BindingFlags.Instance);
    }

    [PatchPostfix]
    public static void Postfix(MongoId sessionId, MongoId traderId, bool showLockedAssorts, ref TraderAssort __result)
    {
        try
        {
            TraderUnlocks? unlocks = TraderUnlocks.Instance;
            if (unlocks != null)
            {
                __result = unlocks.Apply(sessionId, traderId, showLockedAssorts, __result);
            }
        }
        catch (Exception) { }
    }
}
