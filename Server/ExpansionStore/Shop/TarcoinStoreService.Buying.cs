using SPTarkov.Server.Core.Models.Common;

namespace ExpansionStore.Server.Shop;

public partial class TarcoinStoreService
{
    public Task<string> RedeemCodeAsync(MongoId sessionId, string code)
    {
        return store.RedeemCodeAsync(sessionId, code, CancellationToken.None);
    }

    public string GetDiscountText(MongoId sessionId)
    {
        if (sessionId.IsEmpty)
        {
            return "";
        }

        LedgerData data = ledger.Load(sessionId.ToString());
        int percent = rules.GetDiscountPercent(data);
        return percent > 0 ? "Code " + data.DiscountCode + ": " + percent + "% off your next purchase" : "";
    }

    public async Task<ShopPurchaseReceipt> TryPurchaseAsync(
        MongoId sessionId,
        string offerId,
        int count,
        int? shownPrice,
        CancellationToken cancellationToken = default
    )
    {
        int wanted = Math.Max(1, count);
        int bought = 0;
        string error = "";
        StoreOrder order = new StoreOrder();
        try
        {
            for (int i = 0; i < wanted; i++)
            {
                PurchaseResponse response = await store.PurchaseAsync(
                    sessionId,
                    offerId,
                    Guid.NewGuid().ToString("N"),
                    shownPrice,
                    cancellationToken,
                    order
                );
                if (!response.Ok)
                {
                    error = response.Error ?? "";
                    break;
                }
                bought++;
            }
        }
        catch (Exception exception)
        {
            logger.Error("[ExpansionStore] " + PlayerName.Of(sessionId) + " couldn't buy " + offerId + ": " + exception);
            error = "server_error";
        }

        if (bought > 0)
        {
            return new ShopPurchaseReceipt(ShopPurchaseOutcome.Success, Guid.NewGuid().ToString("N"))
            {
                Bought = bought,
                StoppedBy = bought < wanted ? OutcomeFor(error) : ShopPurchaseOutcome.Success,
            };
        }

        return new ShopPurchaseReceipt(OutcomeFor(error));
    }

    private static ShopPurchaseOutcome OutcomeFor(string error)
    {
        switch (error)
        {
            case "insufficient_funds":
                return ShopPurchaseOutcome.InsufficientBalance;
            case "price_changed":
                return ShopPurchaseOutcome.PriceChanged;
            case "already_owned":
            case "exchange_limit":
            case "stash_cap":
                return ShopPurchaseOutcome.PurchaseLimitExceeded;
            case "unknown_offer":
            case "offer_not_found":
                return ShopPurchaseOutcome.OfferNotFound;
            default:
                return ShopPurchaseOutcome.NotDeliverable;
        }
    }

    private string RuntimeTextKey(string text)
    {
        string key = "expansionstore.runtime." + text;
        _runtimeText.TryAdd(key, text);
        return key;
    }
}
