using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Traders;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Servers;

namespace ExpansionStore.Server;

public class CardNote
{
    public CardNote(string text, bool locked)
    {
        Text = text;
        Locked = locked;
    }

    public string Text { get; }

    public bool Locked { get; }
}

[Injectable(InjectionType.Singleton)]
public class RequirementChecker(
    StoreCatalog catalog,
    TarCoinLedger ledger,
    SaveServer saveServer,
    TraderHelper traderHelper,
    ExchangeLimiter exchangeLimiter,
    ClientMods clientMods,
    StoreApi api,
    CardRules rules,
    ISptLogger<RequirementChecker> logger
)
{
    public string? GetClientModReason(MongoId sessionId, OfferGrant grant)
    {
        if (string.IsNullOrEmpty(grant.RequiresClientMod) || clientMods.Has(sessionId, grant.RequiresClientMod))
        {
            return null;
        }

        if (clientMods.Has(sessionId, ClientMods.TaskSkipOff))
        {
            return "Turned off in F12";
        }

        return "Requires " + grant.RequiresClientMod;
    }

    public string? GetCustomReason(MongoId sessionId, SptProfile profile, string offerId, OfferGrant grant)
    {
        if (grant.Requirements == null || grant.Requirements.Custom.Count == 0)
        {
            return null;
        }

        List<string> missing = new List<string>();
        foreach (CustomKindUse use in grant.Requirements.Custom)
        {
            RequirementKind? kind = api.FindRequirement(use.Kind ?? "");
            if (kind == null)
            {
                missing.Add("the mod that adds '" + use.Kind + "'");
                continue;
            }

            try
            {
                string? text = kind.Check(new OfferContext(sessionId, profile, offerId, grant.Name, use.Data));
                if (text != null)
                {
                    missing.Add(text);
                }
            }
            catch (Exception error)
            {
                logger.Error("[ExpansionStore] custom lock '" + use.Kind + "' failed for '" + grant.Name + "': " + error);
                missing.Add(kind.Name + " (couldn't be checked)");
            }
        }

        return missing.Count == 0 ? null : "Requires " + string.Join(" · ", missing);
    }

    public string? GetUnmetReason(PmcData pmc, LedgerData data, OfferGrant grant)
    {
        OfferRequirements? requirements = grant.Requirements;
        if (requirements == null)
        {
            return null;
        }

        if (requirements.HideoutArea >= 0 && requirements.HideoutLevel > 0)
        {
            int built = 0;
            if (pmc.Hideout?.Areas != null)
            {
                foreach (BotHideoutArea area in pmc.Hideout.Areas)
                {
                    if ((int)area.Type == requirements.HideoutArea)
                    {
                        built = area.Level ?? 0;
                    }
                }
            }

            string areaName = HideoutKits.AreaName(requirements.HideoutArea);
            if (built >= requirements.HideoutLevel)
            {
                return areaName + " Level " + requirements.HideoutLevel + " is already built";
            }

            if (built < requirements.HideoutLevel - 1)
            {
                return "Requires " + areaName + " Level " + (requirements.HideoutLevel - 1);
            }
        }

        List<string> missing = new List<string>();

        int level = pmc.Info?.Level ?? 0;
        if (requirements.Level > 0 && level < requirements.Level)
        {
            missing.Add("level " + requirements.Level);
        }

        int prestige = pmc.Info?.PrestigeLevel ?? 0;
        if (requirements.Prestige > 0 && prestige < requirements.Prestige)
        {
            missing.Add("prestige " + requirements.Prestige);
        }

        if (requirements.MaxLevel > 0 && level >= requirements.MaxLevel)
        {
            if (missing.Count == 0)
            {
                return "Only below level " + requirements.MaxLevel;
            }

            missing.Add("below level " + requirements.MaxLevel);
        }

        foreach (TraderRequirement trader in requirements.Traders)
        {
            if (GetLoyaltyLevel(pmc, trader.Id) < trader.LoyaltyLevel)
            {
                missing.Add(GetTraderName(trader.Id) + " LL" + trader.LoyaltyLevel);
            }
        }

        foreach (string offerId in requirements.OwnedOffers)
        {
            if (!data.OwnedOffers.Contains(offerId))
            {
                OfferGrant? needed = catalog.GetGrant(offerId);
                missing.Add(needed != null ? needed.Name : offerId);
            }
        }

        if (missing.Count == 0)
        {
            return null;
        }

        return "Requires " + string.Join(" · ", missing);
    }

    public Dictionary<string, string> FindLocked(MongoId sessionId, IEnumerable<string> offerIds)
    {
        Dictionary<string, string> locked = new Dictionary<string, string>();
        foreach (KeyValuePair<string, CardNote> entry in FindCardNotes(sessionId, offerIds))
        {
            if (entry.Value.Locked)
            {
                locked[entry.Key] = entry.Value.Text;
            }
        }

        return locked;
    }

    public Dictionary<string, CardNote> FindCardNotes(MongoId sessionId, IEnumerable<string> offerIds)
    {
        Dictionary<string, CardNote> notes = new Dictionary<string, CardNote>();

        List<string> withRequirements = new List<string>();
        foreach (string offerId in offerIds)
        {
            OfferGrant? grant = catalog.GetGrant(offerId);
            if (
                grant != null
                && (
                    grant.Requirements != null
                    || grant.Exchange
                    || grant.Tokens.Count > 0
                    || grant.TraderUnlocks.Count > 0
                    || rules.HasRules(offerId)
                )
            )
            {
                withRequirements.Add(offerId);
            }
        }

        if (withRequirements.Count == 0)
        {
            return notes;
        }

        SptProfile? profile = null;
        PmcData? pmc = null;
        LedgerData? data = null;
        try
        {
            if (!sessionId.IsEmpty)
            {
                profile = saveServer.GetProfile(sessionId);
                pmc = profile?.CharacterData?.PmcData;
                data = ledger.Load(sessionId.ToString());
            }
        }
        catch (Exception error)
        {
            logger.Warning("[ExpansionStore] couldn't read " + PlayerName.Of(sessionId) + " to check offer requirements: " + error);
        }

        DateTime now = DateTime.UtcNow;

        foreach (string offerId in withRequirements)
        {
            if (profile == null || pmc == null || data == null)
            {
                notes[offerId] = new CardNote("Requirements can't be checked right now", true);
                continue;
            }

            OfferGrant grant = catalog.GetGrant(offerId)!;
            string? reason = GetClientModReason(sessionId, grant)
                ?? GetUnmetReason(pmc, data, grant)
                ?? GetCustomReason(sessionId, profile, offerId, grant)
                ?? rules.GetBlockReason(offerId, data, now);
            if (reason != null)
            {
                notes[offerId] = new CardNote(reason, true);
                continue;
            }

            string? info = rules.GetInfo(offerId, data, now);
            if (info != null)
            {
                notes[offerId] = new CardNote(info, false);
                continue;
            }

            if (grant.TraderUnlocks.Count > 0 && TraderUnlocks.Instance != null)
            {
                notes[offerId] = new CardNote(TraderUnlocks.Instance.Describe(grant), false);
                continue;
            }

            if (grant.Tokens.Count > 0)
            {
                int have = 0;
                foreach (string kind in grant.Tokens.Keys)
                {
                    data.Tokens.TryGetValue(kind, out int count);
                    have += count;
                }
                notes[offerId] = new CardNote("You have " + have, false);
                continue;
            }

            if (grant.Exchange)
            {
                long price = catalog.GetAvailability(offerId)?.Price ?? 0;
                long remaining = exchangeLimiter.GetRemaining(data, now);
                if (price > remaining)
                {
                    DateTime? freeAt = exchangeLimiter.WhenAffordable(data, price, now);
                    string text = freeAt.HasValue
                        ? "Available again in " + ExchangeLimiter.FormatWait(freeAt.Value - now)
                        : "Over the " + exchangeLimiter.Limit + " TC exchange limit";
                    notes[offerId] = new CardNote(text, true);
                }
                else
                {
                    notes[offerId] = new CardNote(remaining + " of " + exchangeLimiter.Limit + " TC exchange left", false);
                }
            }
        }

        return notes;
    }

    public Dictionary<string, OfferAvailability> ApplyTo(MongoId sessionId, Dictionary<string, OfferAvailability> shared)
    {
        Dictionary<string, OfferAvailability> result = new Dictionary<string, OfferAvailability>(shared);
        Dictionary<string, string> locked = FindLocked(sessionId, shared.Keys);

        foreach (KeyValuePair<string, string> entry in locked)
        {
            OfferAvailability original = shared[entry.Key];
            if (!original.Purchasable)
            {
                continue;
            }

            OfferAvailability lockedCopy = new OfferAvailability();
            lockedCopy.Purchasable = false;
            lockedCopy.Price = original.Price;
            lockedCopy.Reason = entry.Value;
            result[entry.Key] = lockedCopy;
        }

        return result;
    }

    private static int GetLoyaltyLevel(PmcData pmc, string traderId)
    {
        if (pmc.TradersInfo == null || !MongoId.IsValidMongoId(traderId))
        {
            return 0;
        }

        if (pmc.TradersInfo.TryGetValue(new MongoId(traderId), out TraderInfo? info) && info != null)
        {
            return info.LoyaltyLevel ?? 0;
        }

        return 0;
    }

    private string GetTraderName(string traderId)
    {
        if (!MongoId.IsValidMongoId(traderId))
        {
            logger.Warning("[ExpansionStore] offer requirement names trader '" + traderId + "', which isn't a valid id");
            return traderId;
        }

        TraderBase? trader = traderHelper.GetTrader(new MongoId(traderId));
        if (trader == null || string.IsNullOrEmpty(trader.Nickname))
        {
            return traderId;
        }

        return trader.Nickname;
    }
}
