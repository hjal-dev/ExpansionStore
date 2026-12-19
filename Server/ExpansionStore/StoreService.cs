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
    private const int RememberedRequests = 200;

    private const long MailStorageSeconds = 365L * 24 * 60 * 60;

    public Task<PurchaseResponse> PurchaseAsync(
        MongoId sessionId,
        string? offerId,
        string? requestId,
        int? shownPrice,
        CancellationToken cancellationToken
    )
    {
        return BuyAsync(sessionId, offerId, requestId, shownPrice, false, "", cancellationToken);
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
            logger.Info("[ExpansionStore] " + PlayerName.Of(sessionId) + " redeemed the discount code " + data.DiscountCode);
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
        return BuyAsync(sessionId, offerId, requestId, null, true, reason, cancellationToken);
    }

    private async Task<PurchaseResponse> BuyAsync(
        MongoId sessionId,
        string? offerId,
        string? requestId,
        int? shownPrice,
        bool free,
        string reason,
        CancellationToken cancellationToken
    )
    {
        List<StorePurchase> done = new List<StorePurchase>();
        PurchaseResponse response = await BuyLockedAsync(sessionId, offerId, requestId, shownPrice, free, reason, done, cancellationToken);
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
        List<StorePurchase> done,
        CancellationToken cancellationToken
    )
    {
        string profileId = sessionId.ToString();

        if (string.IsNullOrEmpty(offerId) || string.IsNullOrEmpty(requestId) || requestId.Length > 64)
        {
            return Refuse(sessionId, "bad_request", "offerId and requestId (up to 64 characters) are both required");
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
                return Refuse(sessionId, "no_profile", "No PMC profile for this session");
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
                return Refuse(sessionId, "unknown_offer", "No offer " + offerId);
            }

            if (!availability.Purchasable && !(free && api.IsHidden(offerId)))
            {
                return Refuse(sessionId, "not_purchasable", grant.Name + ": " + availability.Reason);
            }

            if (free && grant.Exchange)
            {
                return Refuse(sessionId, "not_purchasable", grant.Name + " is a TarCoin exchange and can't be given");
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
                    return Refuse(sessionId, "requirements_not_met", grant.Name + ": " + unmet);
                }
            }

            int price = free ? 0 : rules.GetPrice(sessionId, profile, data, offerId, availability.Price, grant.Exchange);
            if (shownPrice.HasValue && shownPrice.Value != price)
            {
                return Refuse(sessionId, "price_changed", grant.Name + " costs " + price + " TC now, the card showed " + shownPrice.Value);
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
                        sessionId,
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
                return Refuse(sessionId, "already_owned", grant.Name + " is already bought");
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
                return Refuse(sessionId, "already_owned", "You already have everything in " + grant.Name);
            }

            Gift? gift = null;
            if (grant.Gift != null)
            {
                if (WalletService.GetReceivedGiftIds(profile).Contains(grant.Gift))
                {
                    return Refuse(sessionId, "already_owned", grant.Name + ": gift " + grant.Gift + " was already received");
                }

                gift = giftService.GetGiftById(grant.Gift);
                if (gift == null)
                {
                    return Refuse(sessionId, "not_purchasable", grant.Name + ": gift " + grant.Gift + " doesn't exist on this server");
                }
            }

            int rowsCap = settings.Config.StashRowsCap;
            if (grant.StashRows > 0 && data.StashRowsBought + grant.StashRows > rowsCap)
            {
                return Refuse(
                    sessionId,
                    "stash_cap",
                    grant.Name + " would take bought stash lines to " + (data.StashRowsBought + grant.StashRows) + ", the cap is " + rowsCap
                );
            }

            long balance = GetBalance(pmc, data);
            if (!free && balance < price)
            {
                return Refuse(sessionId, "insufficient_funds", grant.Name + " costs " + price + ", balance is " + balance);
            }

            List<Item> mailItems = BuildMailItems(grant);
            List<Item> kitItems = BuildKitItems(grant);
            if (grant.ItemTree.HasValue && kitItems.Count == 0)
            {
                return Refuse(sessionId, "not_purchasable", grant.Name + ": the kit's loadout couldn't be read");
            }
            mailItems.AddRange(kitItems);

            if (!free && !rules.TryTakeStock(offerId))
            {
                return Refuse(sessionId, "requirements_not_met", grant.Name + ": Sold out");
            }

            string? customProblem = DeliverCustomRewards(sessionId, profile, offerId, requestId, grant, data);
            if (customProblem != null)
            {
                if (!free)
                {
                    rules.ReturnStock(offerId);
                }
                return Refuse(sessionId, "delivery_failed", grant.Name + ": " + customProblem);
            }

            PurchaseResponse response = new PurchaseResponse();

            if (grant.StashRows > 0)
            {
                MongoId? bonusId = profileHelper.AddStashRowsBonusToProfile(sessionId, grant.StashRows);
                if (bonusId == null)
                {
                    if (!free)
                    {
                        rules.ReturnStock(offerId);
                    }
                    return Refuse(sessionId, "delivery_failed", "This profile has no bonus list, so stash rows can't be added");
                }

                await SendStashRowsNotification(sessionId, pmc, grant.StashRows);
                response.DeliveredStashRows = grant.StashRows;
            }

            if (mailItems.Count > 0)
            {
                mailSendService.SendSystemMessageToPlayer(sessionId, "Expansion Store: " + grant.Name, mailItems, MailStorageSeconds);
                response.DeliveredItems = mailItems.Count;
            }

            if (gift != null)
            {
                response.DeliveredItems += DeliverGift(sessionId, grant, gift);
            }

            DeliverCustomizations(profile, grant, response);
            if (response.DeliveredCustomizations > 0)
            {
                await SendCustomizationNotification(sessionId);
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
            RememberRequest(data, requestId);

            LedgerEntry entry = new LedgerEntry();
            entry.Time = DateTime.UtcNow.ToString("o");
            entry.Kind = free ? "grant" : "purchase";
            entry.Mod = free && reason.Length > 0 ? reason : null;
            entry.OfferId = offerId;
            entry.Name = grant.Name;
            entry.Amount = price;
            entry.RequestId = requestId;
            data.History.Add(entry);

            ledger.Save(profileId, data);

            await saveServer.SaveProfileAsync(sessionId, cancellationToken);

            logger.Info(
                "[ExpansionStore] "
                    + PlayerName.Of(sessionId)
                    + (free ? " was given '" : " bought '")
                    + grant.Name
                    + "' for "
                    + price
                    + " TarCoins"
                    + DescribeDelivery(response)
            );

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
            return Refuse(sessionId, "grant_disabled", "debugGrantEnabled is false in config.json");
        }

        if (amount <= 0 || amount > 1000000)
        {
            return Refuse(sessionId, "bad_request", "amount must be between 1 and 1,000,000");
        }

        SemaphoreSlim profileLock = ledger.GetLock(profileId);
        await profileLock.WaitAsync(cancellationToken);

        try
        {
            PmcData? pmc = saveServer.GetProfile(sessionId)?.CharacterData?.PmcData;
            if (pmc == null)
            {
                return Refuse(sessionId, "no_profile", "No PMC profile for this session");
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

    private static void RememberRequest(LedgerData data, string requestId)
    {
        data.ProcessedRequests.Add(requestId);

        while (data.ProcessedRequests.Count > RememberedRequests)
        {
            data.ProcessedRequests.RemoveAt(0);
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

    private static string DescribeDelivery(PurchaseResponse response)
    {
        List<string> parts = new List<string>();
        if (response.DeliveredCustomizations > 0)
        {
            parts.Add(response.DeliveredCustomizations + " clothing, voice or hideout style(s)");
        }
        if (response.SkippedCustomizations > 0)
        {
            parts.Add(response.SkippedCustomizations + " already owned");
        }
        if (response.DeliveredStashRows > 0)
        {
            parts.Add(response.DeliveredStashRows + " stash line(s)");
        }
        if (response.DeliveredItems > 0)
        {
            parts.Add(response.DeliveredItems + " item stack(s) by mail");
        }

        return parts.Count == 0 ? "" : ": " + string.Join(", ", parts);
    }

    private PurchaseResponse Refuse(MongoId sessionId, string error, string message)
    {
        logger.Info("[ExpansionStore] " + PlayerName.Of(sessionId) + " was refused: " + message + " (" + error + ")");

        PurchaseResponse response = new PurchaseResponse();
        response.Ok = false;
        response.Error = error;
        response.Message = message;
        return response;
    }
}
