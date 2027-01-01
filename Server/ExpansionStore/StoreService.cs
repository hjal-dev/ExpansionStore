using ExpansionStore.Api;
using SPTarkov.Common.Models.Logging;
using SPTarkov.DI.Annotations;
using SPTarkov.Server.Core.Helpers.Items;
using SPTarkov.Server.Core.Helpers.Profile;
using SPTarkov.Server.Core.Helpers.Server;
using SPTarkov.Server.Core.Models.Common;
using SPTarkov.Server.Core.Models.Eft.Common;
using SPTarkov.Server.Core.Models.Eft.Common.Tables;
using SPTarkov.Server.Core.Models.Eft.Profile;
using SPTarkov.Server.Core.Models.Spt.Config;
using SPTarkov.Server.Core.Servers;
using SPTarkov.Server.Core.Services.Commerce;
using SPTarkov.Server.Core.Utils;
using SPTarkov.Server.Core.Utils.Cloners;

namespace ExpansionStore.Server;

public class StoreOrder
{
    public int? DiscountPercent { get; set; }
}

[Injectable(InjectionType.Singleton)]
public partial class StoreService(
    ModSettings settings,
    StoreCatalog catalog,
    TarCoinEarningsReader earnings,
    TarCoinLedger ledger,
    SaveServer saveServer,
    ProfileHelper profileHelper,
    NotificationSendHelper notificationSendHelper,
    MailSendService mailSendService,
    ItemHelper itemHelper,
    RequirementChecker requirements,
    GiftService giftService,
    ICloner cloner,
    ExchangeLimiter exchangeLimiter,
    JsonUtil jsonUtil,
    StoreApi api,
    TarCoinNotices notices,
    CardRules rules,
    ISptLogger<StoreService> logger
)
{
    private const long MailStorageSeconds = 365L * 24 * 60 * 60;

    public Task<PurchaseResponse> PurchaseAsync(
        MongoId sessionId,
        string? offerId,
        string? requestId,
        int? shownPrice,
        CancellationToken cancellationToken,
        StoreOrder? order = null
    )
    {
        return BuyAsync(sessionId, offerId, requestId, shownPrice, false, "", order ?? new StoreOrder(), cancellationToken);
    }

    public async Task<string> RedeemCodeAsync(MongoId sessionId, string code, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(code) || code.Length > 32)
        {
            return "Type a code first";
        }

        string profileId = sessionId.ToString();
        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        await profileLock.WaitAsync(cancellationToken);
        try
        {
            LedgerData data = ledger.Load(profileId);
            string? problem = rules.RedeemCode(data, code);
            if (problem != null)
            {
                return problem;
            }

            ledger.Save(profileId, data);
            return "Code redeemed: " + rules.GetDiscountPercent(data) + "% off your next purchase";
        }
        finally
        {
            profileLock.Release();
        }
    }

    public Task<PurchaseResponse> GiveCardAsync(
        MongoId sessionId,
        string offerId,
        string requestId,
        string reason,
        CancellationToken cancellationToken
    )
    {
        return BuyAsync(sessionId, offerId, requestId, null, true, reason, new StoreOrder(), cancellationToken);
    }

    private async Task<PurchaseResponse> BuyAsync(
        MongoId sessionId,
        string? offerId,
        string? requestId,
        int? shownPrice,
        bool free,
        string reason,
        StoreOrder order,
        CancellationToken cancellationToken
    )
    {
        List<StorePurchase> done = new List<StorePurchase>();
        PurchaseResponse response = await BuyLockedAsync(
            sessionId,
            offerId,
            requestId,
            shownPrice,
            free,
            reason,
            order,
            done,
            cancellationToken
        );
        foreach (StorePurchase purchase in done)
        {
            api.ReportPurchase(sessionId, purchase);
        }

        if (done.Count > 0)
        {
            notices.Ping(sessionId);
        }

        return response;
    }

    private async Task<PurchaseResponse> BuyLockedAsync(
        MongoId sessionId,
        string? offerId,
        string? requestId,
        int? shownPrice,
        bool free,
        string reason,
        StoreOrder order,
        List<StorePurchase> done,
        CancellationToken cancellationToken
    )
    {
        string profileId = sessionId.ToString();

        if (string.IsNullOrEmpty(offerId) || string.IsNullOrEmpty(requestId) || (!free && requestId.Length > 64))
        {
            return Refuse("bad_request", "offerId and requestId (up to 64 characters) are both required");
        }

        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        await profileLock.WaitAsync(cancellationToken);
        PurchaseScope scope = ledger.EnterPurchase();

        try
        {
            SptProfile? profile = saveServer.GetProfile(sessionId);
            PmcData? pmc = profile?.CharacterData?.PmcData;
            if (profile == null || pmc == null)
            {
                return Refuse("no_profile", "No PMC profile for this session");
            }

            LedgerData data = ledger.Load(profileId);

            if (data.ProcessedRequests.Contains(requestId))
            {
                PurchaseResponse repeat = Succeed(pmc, data);
                repeat.Repeated = true;
                repeat.Message = "Request " + requestId + " already went through";
                return repeat;
            }

            OfferGrant? grant = catalog.GetGrant(offerId);
            OfferAvailability? availability = catalog.GetAvailability(offerId);
            if (grant == null || availability == null)
            {
                return Refuse("unknown_offer", "No offer " + offerId);
            }

            if (!availability.Purchasable && !(free && api.IsHidden(offerId)))
            {
                return Refuse("not_purchasable", grant.Name + ": " + availability.Reason);
            }

            if (free && grant.Exchange)
            {
                return Refuse("not_purchasable", grant.Name + " is a TarCoin exchange and can't be given");
            }

            DateTime boughtAt = DateTime.UtcNow;
            if (!free)
            {
                string? unmet = requirements.GetClientModReason(sessionId, grant)
                    ?? requirements.GetUnmetReason(pmc, data, grant)
                    ?? requirements.GetCustomReason(sessionId, profile, offerId, grant)
                    ?? rules.GetBlockReason(offerId, data, boughtAt);
                if (unmet != null)
                {
                    return Refuse("requirements_not_met", grant.Name + ": " + unmet);
                }
            }

            int discountPercent = order.DiscountPercent ?? rules.GetDiscountPercent(data);
            int price = free ? 0 : rules.GetPrice(sessionId, profile, offerId, availability.Price, grant.Exchange, discountPercent);
            if (shownPrice.HasValue && shownPrice.Value != price)
            {
                return Refuse("price_changed", grant.Name + " costs " + price + " TC now, the card showed " + shownPrice.Value);
            }

            if (grant.Exchange && !free)
            {
                DateTime now = DateTime.UtcNow;
                long remaining = exchangeLimiter.GetRemaining(data, now);
                if (price > remaining)
                {
                    DateTime? freeAt = exchangeLimiter.WhenAffordable(data, price, now);
                    string when = freeAt.HasValue ? ". Available again in " + ExchangeLimiter.FormatWait(freeAt.Value - now) : "";
                    return Refuse(
                        "exchange_limit",
                        grant.Name
                            + " costs "
                            + price
                            + " TC, "
                            + remaining
                            + " of "
                            + exchangeLimiter.Limit
                            + " TC exchange budget left"
                            + when
                    );
                }
            }

            if (!grant.Countable && data.OwnedOffers.Contains(offerId))
            {
                return Refuse("already_owned", grant.Name + " is already bought");
            }

            int alreadyUnlocked = CountAlreadyUnlocked(profile, grant);
            if (
                grant.StashRows == 0
                && grant.Items.Count == 0
                && grant.Custom.Count == 0
                && grant.Tokens.Count == 0
                && !grant.ItemTree.HasValue
                && grant.Gift == null
                && grant.Customizations.Count > 0
                && alreadyUnlocked == grant.Customizations.Count
            )
            {
                return Refuse("already_owned", "You already have everything in " + grant.Name);
            }

            Gift? gift = null;
            if (grant.Gift != null)
            {
                if (WalletService.GetReceivedGiftIds(profile).Contains(grant.Gift))
                {
                    return Refuse("already_owned", grant.Name + ": gift " + grant.Gift + " was already received");
                }

                gift = giftService.GetGiftById(grant.Gift);
                if (gift == null)
                {
                    return Refuse("not_purchasable", grant.Name + ": gift " + grant.Gift + " doesn't exist on this server");
                }
            }

            int rowsCap = settings.Config.StashRowsCap;
            if (grant.StashRows > 0 && data.StashRowsBought + grant.StashRows > rowsCap)
            {
                return Refuse(
                    "stash_cap",
                    grant.Name + " would take bought stash lines to " + (data.StashRowsBought + grant.StashRows) + ", the cap is " + rowsCap
                );
            }

            long balance = GetBalance(pmc, data);
            if (!free && balance < price)
            {
                return Refuse("insufficient_funds", grant.Name + " costs " + price + ", balance is " + balance);
            }

            List<Item> mailItems = BuildMailItems(grant);
            List<Item> kitItems = BuildKitItems(grant);
            if (grant.ItemTree.HasValue && kitItems.Count == 0)
            {
                return Refuse("not_purchasable", grant.Name + ": the kit's loadout couldn't be read");
            }
            mailItems.AddRange(kitItems);

            string? customProblem = CheckCustomRewards(sessionId, profile, offerId, grant);
            if (customProblem != null)
            {
                return Refuse("delivery_failed", grant.Name + ": " + customProblem);
            }

            if (grant.StashRows > 0 && pmc.Bonuses == null)
            {
                return Refuse("delivery_failed", "This profile has no bonus list, so stash rows can't be added");
            }

            LedgerData beforePurchase = ledger.Load(profileId);
            if (!free && !rules.TryTakeStock(offerId))
            {
                return Refuse("requirements_not_met", grant.Name + ": Sold out");
            }

            foreach (KeyValuePair<string, int> token in grant.Tokens)
            {
                data.Tokens.TryGetValue(token.Key, out int had);
                data.Tokens[token.Key] = had + token.Value;
            }

            data.Spent += price;
            data.StashRowsBought += grant.StashRows;
            if (grant.StashRows > 0)
            {
                data.StashRowsCharacter = NewCharacter.CharacterOf(pmc);
            }
            AddOwned(data, grant, offerId);
            rules.RecordPurchase(offerId, data, boughtAt, !free);
            data.RememberRequest(requestId);

            LedgerEntry entry = new LedgerEntry();
            entry.Time = DateTime.UtcNow.ToString("o");
            entry.Kind = free ? "grant" : "purchase";
            entry.Mod = free && reason.Length > 0 ? reason : null;
            entry.OfferId = offerId;
            entry.Name = grant.Name;
            entry.Amount = price;
            entry.RequestId = requestId;
            data.History.Add(entry);

            PurchaseResponse response = new PurchaseResponse();
            bool paid = false;
            try
            {
                ledger.Save(profileId, data);
                paid = true;

                string? deliveryProblem = await DeliverAsync(
                    sessionId,
                    profile,
                    pmc,
                    offerId,
                    requestId,
                    grant,
                    gift,
                    mailItems,
                    data,
                    response
                );
                if (deliveryProblem != null)
                {
                    UndoPurchase(sessionId, beforePurchase, paid, offerId, free);
                    return Refuse("delivery_failed", grant.Name + ": " + deliveryProblem);
                }
            }
            catch
            {
                UndoPurchase(sessionId, beforePurchase, paid, offerId, free);
                throw;
            }

            if (data.BonusCredits != beforePurchase.BonusCredits)
            {
                SaveRewardTarCoins(sessionId, data);
            }

            order.DiscountPercent = discountPercent;

            await SavePaidProfileAsync(sessionId);

            if (data.Notices.Count > 0)
            {
                notices.Ping(sessionId);
            }

            StorePurchase purchase = new StorePurchase();
            purchase.OfferId = offerId;
            purchase.Name = grant.Name;
            purchase.Price = price;
            purchase.Free = free;
            purchase.Reason = reason;
            purchase.RequestId = requestId;
            StoreCard? card = api.FindCard(offerId);
            purchase.AddonId = card != null ? card.AddonId : rules.FindAddonOf(offerId);
            purchase.CardId = card != null ? card.Id : offerId;
            done.Add(purchase);

            PurchaseResponse finished = Succeed(pmc, data);
            finished.DeliveredCustomizations = response.DeliveredCustomizations;
            finished.SkippedCustomizations = response.SkippedCustomizations;
            finished.DeliveredStashRows = response.DeliveredStashRows;
            finished.DeliveredItems = response.DeliveredItems;
            return finished;
        }
        finally
        {
            scope.Open = false;
            profileLock.Release();
        }
    }

    public async Task<PurchaseResponse> GrantAsync(MongoId sessionId, long amount, CancellationToken cancellationToken)
    {
        string profileId = sessionId.ToString();

        if (!settings.Config.DebugGrantEnabled)
        {
            return Refuse("grant_disabled", "debugGrantEnabled is false in config.json");
        }

        if (amount <= 0 || amount > 1000000)
        {
            return Refuse("bad_request", "amount must be between 1 and 1,000,000");
        }

        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        await profileLock.WaitAsync(cancellationToken);

        try
        {
            PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
            if (pmc == null)
            {
                return Refuse("no_profile", "No PMC profile for this session");
            }

            LedgerData data = ledger.Load(profileId);
            data.BonusCredits += amount;

            LedgerEntry entry = new LedgerEntry();
            entry.Time = DateTime.UtcNow.ToString("o");
            entry.Kind = "grant";
            entry.Amount = amount;
            data.History.Add(entry);

            ledger.Save(profileId, data);

            logger.Warning(
                "[ExpansionStore] DEBUG GRANT: "
                    + amount
                    + " TarCoins to "
                    + PlayerName.Of(sessionId)
                    + " (bonus credits now "
                    + data.BonusCredits
                    + ")"
            );

            PurchaseResponse response = Succeed(pmc, data);
            response.Message = "Granted " + amount + " TarCoins";
            return response;
        }
        finally
        {
            profileLock.Release();
        }
    }

    public async Task<PurchaseResponse> ResetBalanceAsync(MongoId sessionId, CancellationToken cancellationToken)
    {
        string profileId = sessionId.ToString();
        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        await profileLock.WaitAsync(cancellationToken);

        try
        {
            PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
            if (pmc == null)
            {
                return Refuse("no_profile", "No PMC profile for this session");
            }

            LedgerData data = ledger.Load(profileId);
            long balance = GetBalance(pmc, data);
            long creditsAtZero = data.Spent - earnings.Earned(pmc);
            if (data.BonusCredits != creditsAtZero)
            {
                data.BonusCredits = creditsAtZero;

                LedgerEntry entry = new LedgerEntry();
                entry.Time = DateTime.UtcNow.ToString("o");
                entry.Kind = "reset";
                entry.Amount = balance;
                data.History.Add(entry);

                ledger.Save(profileId, data);
            }

            return Succeed(pmc, data);
        }
        finally
        {
            profileLock.Release();
        }
    }

    private long GetBalance(PmcData pmc, LedgerData data)
    {
        long earned = earnings.Earned(pmc);
        return WalletService.ComputeBalance(earned, data);
    }

    private const string EquipmentTemplate = "55d7217a4bdc2d86028b456d";

    private static void AddOwned(LedgerData data, OfferGrant grant, string offerId)
    {
        if (!data.OwnedOffers.Contains(offerId))
        {
            data.OwnedOffers.Add(offerId);
        }

        foreach (string covered in grant.CoveredOffers)
        {
            if (!data.OwnedOffers.Contains(covered))
            {
                data.OwnedOffers.Add(covered);
            }
        }
    }

    public async Task SavePaidProfileAsync(MongoId sessionId)
    {
        try
        {
            await saveServer.SaveProfileAsync(sessionId);
        }
        catch (Exception error)
        {
            logger.Error(
                "[ExpansionStore] "
                    + PlayerName.Of(sessionId)
                    + " paid, but the profile couldn't be written ("
                    + error.GetType().Name
                    + "). SPT tries again when the profile changes. Check for free disk space and programs that block user/profiles"
            );
        }
    }

    private PurchaseResponse Succeed(PmcData pmc, LedgerData data)
    {
        PurchaseResponse response = new PurchaseResponse();
        response.Ok = true;
        response.Balance = GetBalance(pmc, data);
        response.OwnedOffers = new List<string>(data.OwnedOffers);
        return response;
    }

    private static PurchaseResponse Refuse(string error, string message)
    {
        PurchaseResponse response = new PurchaseResponse();
        response.Ok = false;
        response.Error = error;
        response.Message = message;
        return response;
    }
}
